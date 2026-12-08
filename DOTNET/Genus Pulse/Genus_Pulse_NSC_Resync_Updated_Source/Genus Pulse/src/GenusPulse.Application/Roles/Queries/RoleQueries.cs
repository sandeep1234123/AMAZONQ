using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Exceptions;
using MediatR;

namespace GenusPulse.Application.Roles.Queries;

public record GetAllRolesQuery : IRequest<List<RoleDto>>;
public record GetRoleByIdQuery(long RoleId) : IRequest<RoleDetailDto>;
public record GetAllPermissionsQuery : IRequest<List<PermissionDto>>;

public class GetAllRolesQueryHandler(IRoleRepository repo) : IRequestHandler<GetAllRolesQuery, List<RoleDto>>
{
    public async Task<List<RoleDto>> Handle(GetAllRolesQuery request, CancellationToken ct)
    {
        var roles = await repo.GetAllAsync();
        return roles.Select(r => new RoleDto(r.RoleId, r.RoleName, r.Description, r.IsSystem)).ToList();
    }
}

public class GetRoleByIdQueryHandler(IRoleRepository repo) : IRequestHandler<GetRoleByIdQuery, RoleDetailDto>
{
    public async Task<RoleDetailDto> Handle(GetRoleByIdQuery request, CancellationToken ct)
    {
        var role = await repo.GetByIdAsync(request.RoleId)
            ?? throw new NotFoundException("Role", request.RoleId);
        var permissions = await repo.GetPermissionsByRoleAsync(request.RoleId);
        return new RoleDetailDto(role.RoleId, role.RoleName, role.Description, role.IsSystem,
            permissions.Select(p => new PermissionDto(p.Key, p.MenuKey, p.Label, p.Description)).ToList());
    }
}

public class GetAllPermissionsQueryHandler(IRoleRepository repo) : IRequestHandler<GetAllPermissionsQuery, List<PermissionDto>>
{
    public async Task<List<PermissionDto>> Handle(GetAllPermissionsQuery request, CancellationToken ct)
    {
        var perms = await repo.GetAllPermissionsAsync();
        return perms.Select(p => new PermissionDto(p.Key, p.MenuKey, p.Label, p.Description)).ToList();
    }
}

public record RoleDto(long RoleId, string RoleName, string Description, bool IsSystem);
public record RoleDetailDto(long RoleId, string RoleName, string Description, bool IsSystem, List<PermissionDto> Permissions);
public record PermissionDto(string Key, string MenuKey, string Label, string Description);
