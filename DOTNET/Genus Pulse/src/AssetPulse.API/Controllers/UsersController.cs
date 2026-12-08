using AssetPulse.Application.Users.Commands;
using AssetPulse.Application.Users.Queries;
using AssetPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AssetPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "users:read")]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null)
    {
        var result = await mediator.Send(new GetUsersQuery(page, pageSize, search));
        return Ok(ApiResponse<PagedResponse<UserDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "users:read")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await mediator.Send(new GetUserByIdQuery(id));
        return Ok(ApiResponse<UserDto>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "users:create")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        var id = await mediator.Send(new CreateUserCommand(
            request.Username, request.Password, request.FullName, request.Email, request.Mobile, request.RoleId));
        return Ok(ApiResponse<long>.Ok(id, "User created successfully."));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "users:update")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserRequest request)
    {
        await mediator.Send(new UpdateUserCommand(id, request.FullName, request.Email,
            request.Mobile, request.IsActive, request.RoleId));
        return Ok(ApiResponse<bool>.Ok(true, "User updated successfully."));
    }

    [HttpPatch("{id}/deactivate")]
    [Authorize(Policy = "users:deactivate")]
    public async Task<IActionResult> Deactivate(long id)
    {
        await mediator.Send(new DeactivateUserCommand(id));
        return Ok(ApiResponse<bool>.Ok(true, "User deactivated successfully."));
    }
}

public record CreateUserRequest(string Username, string Password, string FullName, string Email, string Mobile, long RoleId);
public record UpdateUserRequest(string FullName, string Email, string Mobile, bool IsActive, long RoleId);
