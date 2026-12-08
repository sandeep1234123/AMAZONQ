using GenusPulse.Application.Auth.Commands;
using GenusPulse.Application.Auth.DTOs;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Infrastructure.Persistence;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IMediator mediator, DatabaseProfileContext profileContext) : ControllerBase
{
    // Menu key → required permission mapping (mirrors frontend registry)
    private static readonly Dictionary<string, string> MenuPermissions = new()
    {
        ["dashboard"]    = "dashboard:read",
        ["metertracker"] = "metertracker:read",
        ["users"]        = "users:read",
        ["roles"]        = "roles:read"
    };

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var profileId = profileContext.ProfileId
            ?? throw new InvalidOperationException("No database profile was selected for login.");
        var result = await mediator.Send(new LoginCommand(request.Username, request.Password, profileId));
        return Ok(ApiResponse<LoginResponse>.Ok(result, "Login successful."));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await mediator.Send(new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword));
        return Ok(ApiResponse<bool>.Ok(true, "Password changed successfully."));
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId      = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var username    = User.FindFirst(ClaimTypes.Name)?.Value ?? "";
        var fullName    = User.FindFirst("FullName")?.Value ?? "";
        var role        = User.FindFirst(ClaimTypes.Role)?.Value ?? "";
        var permissions = User.FindAll("permission").Select(c => c.Value).ToList();

        var allowedMenuKeys = MenuPermissions
            .Where(kv => permissions.Contains(kv.Value))
            .Select(kv => kv.Key)
            .ToList();

        var me = new MeResponse(userId, username, fullName, role, permissions, allowedMenuKeys);
        return Ok(ApiResponse<MeResponse>.Ok(me));
    }
}
