using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using AssetPulse.Application.Auth.DTOs;
using AssetPulse.Application.Common.Interfaces;
using AssetPulse.SharedKernel.Exceptions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AssetPulse.Application.Auth.Commands;

public record LoginCommand(string Username, string Password) : IRequest<LoginResponse>;
public record ChangePasswordCommand(long UserId, string CurrentPassword, string NewPassword) : IRequest<bool>;

public class LoginCommandHandler(IUserRepository userRepo, IConfiguration config)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await userRepo.GetByUsernameAsync(request.Username)
            ?? throw new UnauthorizedException("Invalid username or password.");

        if (!user.IsActive)
            throw new UnauthorizedException("Account is disabled. Contact administrator.");

        // Real DB stores plain text in login_password column
        if (user.PasswordHash != request.Password)
            throw new UnauthorizedException("Invalid username or password.");

        await userRepo.UpdateLastLoginAsync(user.UserId);

        var role  = user.UserRoles.FirstOrDefault()?.Role?.RoleName ?? "Viewer";
        var token = GenerateToken(user.UserId, user.Username, user.FullName, role, config);

        return new LoginResponse(token, user.Username, user.FullName, role, user.MustChangePassword);
    }

    private static string GenerateToken(long userId, string username, string fullName, string role, IConfiguration config)
    {
        var key    = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:Key"]!));
        var creds  = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name,           username),
            new Claim("FullName",                fullName),
            new Claim(ClaimTypes.Role,           role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };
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

        if (user.PasswordHash != request.CurrentPassword)
            throw new UnauthorizedException("Current password is incorrect.");

        await userRepo.UpdatePasswordAsync(user.UserId, request.NewPassword);
        return true;
    }
}
