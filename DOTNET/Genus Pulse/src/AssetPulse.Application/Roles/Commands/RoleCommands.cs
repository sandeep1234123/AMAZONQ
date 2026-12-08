using AssetPulse.Application.Common.Interfaces;
using AssetPulse.Domain.Users;
using AssetPulse.SharedKernel.Exceptions;
using MediatR;

namespace AssetPulse.Application.Roles.Commands;

public record CreateRoleCommand(string RoleName, string Description, IEnumerable<string> PermissionKeys, long ActorUserId) : IRequest<long>;
public record UpdateRoleCommand(long RoleId, string RoleName, string Description, long ActorUserId) : IRequest<bool>;
public record DeleteRoleCommand(long RoleId, long ActorUserId) : IRequest<bool>;
public record SetRolePermissionsCommand(long RoleId, IEnumerable<string> PermissionKeys, long ActorUserId) : IRequest<bool>;

public class CreateRoleCommandHandler(IRoleRepository roleRepo)
    : IRequestHandler<CreateRoleCommand, long>
{
    public async Task<long> Handle(CreateRoleCommand request, CancellationToken ct)
    {
        var existing = await roleRepo.GetByNameAsync(request.RoleName);
        if (existing is not null)
            throw new ValidationException([$"Role '{request.RoleName}' already exists."]);

        var role = new Role
        {
            RoleName    = request.RoleName,
            Description = request.Description,
            IsSystem    = false,
            IsActive    = true
        };
        var id = await roleRepo.CreateAsync(role);
        await roleRepo.SetPermissionsAsync(id, request.PermissionKeys);
        await roleRepo.LogRoleAuditAsync(request.ActorUserId, "CREATE_ROLE",
            $"Created role '{request.RoleName}' with {request.PermissionKeys.Count()} permissions.");
        return id;
    }
}

public class UpdateRoleCommandHandler(IRoleRepository roleRepo)
    : IRequestHandler<UpdateRoleCommand, bool>
{
    public async Task<bool> Handle(UpdateRoleCommand request, CancellationToken ct)
    {
        var role = await roleRepo.GetByIdAsync(request.RoleId)
            ?? throw new NotFoundException("Role", request.RoleId);

        if (role.IsSystem)
            throw new ValidationException(["System roles cannot be modified."]);

        role.RoleName    = request.RoleName;
        role.Description = request.Description;
        await roleRepo.UpdateAsync(role);
        await roleRepo.LogRoleAuditAsync(request.ActorUserId, "UPDATE_ROLE",
            $"Updated role '{request.RoleName}'.");
        return true;
    }
}

public class DeleteRoleCommandHandler(IRoleRepository roleRepo)
    : IRequestHandler<DeleteRoleCommand, bool>
{
    public async Task<bool> Handle(DeleteRoleCommand request, CancellationToken ct)
    {
        var role = await roleRepo.GetByIdAsync(request.RoleId)
            ?? throw new NotFoundException("Role", request.RoleId);

        if (role.IsSystem)
            throw new ValidationException(["System roles cannot be deleted."]);

        if (await roleRepo.IsInUseAsync(request.RoleId))
            throw new ValidationException(["Role is assigned to users. Reassign users before deleting."]);

        await roleRepo.DeleteAsync(request.RoleId);
        await roleRepo.LogRoleAuditAsync(request.ActorUserId, "DELETE_ROLE",
            $"Deleted role '{role.RoleName}'.");
        return true;
    }
}

public class SetRolePermissionsCommandHandler(IRoleRepository roleRepo)
    : IRequestHandler<SetRolePermissionsCommand, bool>
{
    public async Task<bool> Handle(SetRolePermissionsCommand request, CancellationToken ct)
    {
        var role = await roleRepo.GetByIdAsync(request.RoleId)
            ?? throw new NotFoundException("Role", request.RoleId);

        if (role.IsSystem)
            throw new ValidationException(["System role permissions cannot be changed."]);

        await roleRepo.SetPermissionsAsync(request.RoleId, request.PermissionKeys);
        await roleRepo.LogRoleAuditAsync(request.ActorUserId, "SET_PERMISSIONS",
            $"Set {request.PermissionKeys.Count()} permissions on role '{role.RoleName}'.");
        return true;
    }
}
