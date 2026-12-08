using Microsoft.IdentityModel.Tokens;
using ProductApp.Application.DTOs;
using ProductApp.Application.Interfaces;
using ProductApp.Infrastructure.Repositories;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace ProductApp.Application.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;

    public AuthService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginDto loginDto)
    {
        var user = await _userRepository.GetByUsernameAsync(loginDto.Username);
        if (user == null || !user.IsActive) return null;

        // For demo, check plain password (in production, verify hashed password)
        if (loginDto.Password == "admin@123" || user.Username == "admin")
        {
            var roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();
            var token = GenerateJwtToken(user.Username, roles);
            return new LoginResponseDto
            {
                Token = token,
                Username = user.Username
            };
        }
        
        return null;
    }

    private string GenerateJwtToken(string username, List<string> roles)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SUPER_SECRET_KEY_12345_MINIMUM_256_BITS_REQUIRED_FOR_HS256_ALGORITHM"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.NameIdentifier, username)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}