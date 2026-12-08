using GenusPulse.Application.Roles.Commands;
using GenusPulse.Application.Roles.Queries;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RolesController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "roles:read")]
    public async Task<IActionResult> GetAll()
    {
        var result = await mediator.Send(new GetAllRolesQuery());
        return Ok(ApiResponse<List<RoleDto>>.Ok(result));
    }

    [HttpGet("{id}")]
    [Authorize(Policy = "roles:read")]
    public async Task<IActionResult> GetById(long id)
    {
        var result = await mediator.Send(new GetRoleByIdQuery(id));
        return Ok(ApiResponse<RoleDetailDto>.Ok(result));
    }

    [HttpGet("permissions")]
    [Authorize(Policy = "roles:read")]
    public async Task<IActionResult> GetAllPermissions()
    {
        var result = await mediator.Send(new GetAllPermissionsQuery());
        return Ok(ApiResponse<List<PermissionDto>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "roles:manage")]
    public async Task<IActionResult> Create([FromBody] CreateRoleRequest request)
    {
        var actorId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var id = await mediator.Send(new CreateRoleCommand(
            request.RoleName, request.Description, request.PermissionKeys, actorId));
        return Ok(ApiResponse<long>.Ok(id, "Role created successfully."));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "roles:manage")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateRoleRequest request)
    {
        var actorId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await mediator.Send(new UpdateRoleCommand(id, request.RoleName, request.Description, actorId));
        return Ok(ApiResponse<bool>.Ok(true, "Role updated successfully."));
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "roles:manage")]
    public async Task<IActionResult> Delete(long id)
    {
        var actorId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await mediator.Send(new DeleteRoleCommand(id, actorId));
        return Ok(ApiResponse<bool>.Ok(true, "Role deleted successfully."));
    }

    [HttpPut("{id}/permissions")]
    [Authorize(Policy = "roles:manage")]
    public async Task<IActionResult> SetPermissions(long id, [FromBody] SetPermissionsRequest request)
    {
        var actorId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await mediator.Send(new SetRolePermissionsCommand(id, request.PermissionKeys, actorId));
        return Ok(ApiResponse<bool>.Ok(true, "Permissions updated successfully."));
    }
}

public record CreateRoleRequest(string RoleName, string Description, List<string> PermissionKeys);
public record UpdateRoleRequest(string RoleName, string Description);
public record SetPermissionsRequest(List<string> PermissionKeys);
