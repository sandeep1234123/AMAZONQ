using GenusPulse.Application.Users.Commands;
using GenusPulse.Application.Users.Queries;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? search = null)
    {
        var result = await mediator.Send(new GetUsersQuery(page, pageSize, search));
        return Ok(ApiResponse<PagedResponse<UserDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await mediator.Send(new GetUserByIdQuery(id));
        return Ok(ApiResponse<UserDto>.Ok(result));
    }

    [HttpPost]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        var id = await mediator.Send(new CreateUserCommand(request.Username, request.Password, request.FullName, request.Email, request.Mobile, request.RoleId));
        return Ok(ApiResponse<long>.Ok(id, "User created successfully."));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserRequest request)
    {
        await mediator.Send(new UpdateUserCommand(id, request.FullName, request.Email, request.Mobile, request.IsActive, request.RoleId));
        return Ok(ApiResponse<bool>.Ok(true, "User updated successfully."));
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrator")]
    public async Task<IActionResult> Delete(long id)
    {
        await mediator.Send(new DeleteUserCommand(id));
        return Ok(ApiResponse<bool>.Ok(true, "User deleted successfully."));
    }

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles([FromServices] GenusPulse.Application.Common.Interfaces.IRoleRepository roleRepo)
    {
        var roles = await roleRepo.GetAllAsync();
        return Ok(ApiResponse<object>.Ok(roles));
    }
}

public record CreateUserRequest(string Username, string Password, string FullName, string Email, string Mobile, long RoleId);
public record UpdateUserRequest(string FullName, string Email, string Mobile, bool IsActive, long RoleId);
