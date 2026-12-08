using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;

    public AuthController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IConfiguration configuration, ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _context = context;
    }

    [HttpGet("debug/users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = _userManager.Users.Select(u => new { u.UserName, u.FullName }).ToList();
        var userCount = await _userManager.Users.CountAsync();
        return Ok(new { userCount, users });
    }

    [HttpPost("debug/seed")]
    public async Task<IActionResult> SeedUsers()
    {
        var roleManager = HttpContext.RequestServices.GetRequiredService<RoleManager<IdentityRole>>();
        
        // Create roles
        string[] roles = { "Admin", "Operation", "User" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // Create users
        var users = new[]
        {
            new { Username = "Sandeep", Password = "Admin@123", FullName = "Sandeep Admin", Role = "Admin" },
            new { Username = "Operation", Password = "Operation@123", FullName = "Operation User", Role = "Operation" },
            new { Username = "User", Password = "User@123", FullName = "Regular User", Role = "User" }
        };

        var results = new List<object>();
        foreach (var userData in users)
        {
            var existingUser = await _userManager.FindByNameAsync(userData.Username);
            if (existingUser != null)
            {
                // Delete existing user to recreate with correct password
                await _userManager.DeleteAsync(existingUser);
            }
            
            var user = new ApplicationUser
            {
                UserName = userData.Username,
                FullName = userData.FullName
            };
            
            var result = await _userManager.CreateAsync(user, userData.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, userData.Role);
                results.Add(new { username = userData.Username, status = "created" });
            }
            else
            {
                results.Add(new { username = userData.Username, status = "failed", errors = result.Errors });
            }
        }
        
        return Ok(new { message = "Seeding completed", results });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByNameAsync(request.Username);
        if (user == null)
        {
            await LogAuditAsync("LOGIN_FAILED", $"Login failed - User not found: {request.Username}", request.Username);
            return Unauthorized(new { message = "User not found", username = request.Username });
        }
            
        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            await LogAuditAsync("LOGIN_FAILED", $"Login failed - Invalid password for user: {request.Username}", user.UserName);
            return Unauthorized(new { message = "Invalid password", username = request.Username });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var token = GenerateJwtToken(user, roles);
        
        await LogAuditAsync("LOGIN_SUCCESS", $"User logged in successfully", user.UserName);

        return Ok(new { token, user = new { user.UserName, user.FullName, roles } });
    }

    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        var user = await _userManager.FindByNameAsync(request.Username);
        if (user == null)
            return Ok(new { message = "If user exists, reset instructions sent" });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        return Ok(new { message = "Reset token generated", token, username = user.UserName });
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        var user = await _userManager.FindByNameAsync(request.Username);
        if (user == null)
            return BadRequest(new { message = "Invalid request" });

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(new { message = "Reset failed", errors = result.Errors });

        return Ok(new { message = "Password reset successfully" });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var username = User.Identity?.Name ?? "Unknown";
        await LogAuditAsync("LOGOUT", "User logged out", username);
        return Ok(new { message = "Logged out successfully" });
    }

    private async Task LogAuditAsync(string action, string description, string? username = null)
    {
        var auditLog = new AuditLog
        {
            TableName = "Authentication",
            Action = action,
            UserId = username ?? "System",
            Details = description,
            Timestamp = DateTime.UtcNow
        };
        
        _context.AuditLogs.Add(auditLog);
        await _context.SaveChangesAsync();
    }

    private string GenerateJwtToken(ApplicationUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName!),
            new("FullName", user.FullName ?? "")
        };

        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.Now.AddDays(1),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    public string Username { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    public string Username { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}