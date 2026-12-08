using AssetPulse.Application.Auth.Commands;
using AssetPulse.Application.Auth.DTOs;
using AssetPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AssetPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await mediator.Send(new LoginCommand(request.Username, request.Password));
        return Ok(ApiResponse<LoginResponse>.Ok(result, "Login successful."));
    }

    [HttpPost("change-password")]
    [Microsoft.AspNetCore.Authorization.Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = long.Parse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        await mediator.Send(new ChangePasswordCommand(userId, request.CurrentPassword, request.NewPassword));
        return Ok(ApiResponse<bool>.Ok(true, "Password changed successfully."));
    }
}
