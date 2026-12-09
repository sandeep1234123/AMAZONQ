using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GenusPulse.Application.Auth;
using GenusPulse.Application.Auth.DTOs;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Exceptions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace GenusPulse.Application.Auth.Commands;

public record LoginCommand(string Username, string Password, string ProfileId) : IRequest<LoginResponse>;
public record ChangePasswordCommand(long UserId, string CurrentPassword, string NewPassword) : IRequest<bool>;

public class LoginCommandHandler(IUserRepository userRepo, IRoleRepository roleRepo, IConfiguration config)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await userRepo.GetByUsernameAsync(request.Username)
            ?? throw new UnauthorizedException("Invalid username or password.");

        if (!user.IsActive)
            throw new UnauthorizedException("Account is disabled. Contact administrator.");

        if (!CredentialPasswordHasher.Verify(user.PasswordHash, request.Password, out var shouldUpgrade))
            throw new UnauthorizedException("Invalid username or password.");

        if (shouldUpgrade)
        {
            await userRepo.UpdatePasswordAsync(
                user.UserId,
                CredentialPasswordHasher.Hash(request.Password),
                user.MustChangePassword);
        }

        await userRepo.UpdateLastLoginAsync(user.UserId);

        var role        = user.UserRoles.FirstOrDefault()?.Role?.RoleName ?? "Viewer";
        var roleId      = user.UserRoles.FirstOrDefault()?.RoleId ?? 0;
        var permissions = roleId > 0
            ? (await roleRepo.GetPermissionsByRoleAsync(roleId)).Select(p => p.Key).ToList()
            : new List<string>();

        var token = GenerateToken(user.UserId, user.Username, user.FullName, role, permissions, request.ProfileId, config);
        return new LoginResponse(token, user.Username, user.FullName, role, user.MustChangePassword, permissions);
    }

    private static string GenerateToken(long userId, string username, string fullName,
        string role, List<string> permissions, string profileId, IConfiguration config)
    {
        var key   = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(ClaimTypes.Name,           username),
            new("FullName",                fullName),
            new(ClaimTypes.Role,           role),
            new("database_profile",        profileId),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
        claims.AddRange(permissions.Select(p => new Claim("permission", p)));

        var token = new JwtSecurityToken(
            issuer:             config["Jwt:Issuer"],
            audience:           config["Jwt:Audience"],
            claims:             claims,
            expires:            DateTime.UtcNow.AddHours(8),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class ChangePasswordCommandHandler(IUserRepository userRepo)
    : IRequestHandler<ChangePasswordCommand, bool>
{
    public async Task<bool> Handle(ChangePasswordCommand request, CancellationToken ct)
    {
        var user = await userRepo.GetByIdAsync(request.UserId)
            ?? throw new NotFoundException("User", request.UserId);

        if (!CredentialPasswordHasher.Verify(user.PasswordHash, request.CurrentPassword, out _))
            throw new UnauthorizedException("Current password is incorrect.");

        await userRepo.UpdatePasswordAsync(
            user.UserId,
            CredentialPasswordHasher.Hash(request.NewPassword),
            mustChangePassword: false);
        return true;
    }
}
