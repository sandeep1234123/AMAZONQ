using AssetPulse.Application.Common.Interfaces;
using AssetPulse.Domain.Users;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace AssetPulse.Infrastructure.Persistence.Repositories;

public class RoleRepository(IConfiguration config) : BaseRepository(config), IRoleRepository
{
    public async Task<List<Role>> GetAllAsync()
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync(
            "SELECT id, role_name, COALESCE(description,'') AS description, is_active, COALESCE(is_system,false) AS is_system FROM assetpulse.roles WHERE is_active = true ORDER BY role_name");
        return rows.Select(Map).ToList();
    }

    public async Task<Role?> GetByIdAsync(long roleId)
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync(
            "SELECT id, role_name, COALESCE(description,'') AS description, is_active, COALESCE(is_system,false) AS is_system FROM assetpulse.roles WHERE id = @Id",
            new { Id = roleId });
        return row == null ? null : Map(row);
    }

    public async Task<Role?> GetByNameAsync(string roleName)
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync(
            "SELECT id, role_name, COALESCE(description,'') AS description, is_active, COALESCE(is_system,false) AS is_system FROM assetpulse.roles WHERE role_name = @RoleName",
            new { RoleName = roleName });
        return row == null ? null : Map(row);
    }

    public async Task<long> CreateAsync(Role role)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<long>(@"
            INSERT INTO assetpulse.roles (role_name, description, is_active, is_system, created_date)
            VALUES (@RoleName, @Description, true, false, NOW())
            RETURNING id",
            new { role.RoleName, role.Description });
    }

    public async Task UpdateAsync(Role role)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"
            UPDATE assetpulse.roles SET role_name = @RoleName, description = @Description, updated_date = NOW()
            WHERE id = @RoleId AND COALESCE(is_system, false) = false",
            new { role.RoleName, role.Description, role.RoleId });
    }

    public async Task DeleteAsync(long roleId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE assetpulse.roles SET is_active = false, updated_date = NOW() WHERE id = @RoleId AND COALESCE(is_system, false) = false",
            new { RoleId = roleId });
    }

    public async Task<bool> IsInUseAsync(long roleId)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM assetpulse.user_roles WHERE role_id = @RoleId AND is_deleted = false)",
            new { RoleId = roleId });
    }

    public async Task<bool> IsSystemRoleAsync(long roleId)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(
            "SELECT COALESCE(is_system, false) FROM assetpulse.roles WHERE id = @RoleId",
            new { RoleId = roleId });
    }

    public async Task<List<Permission>> GetAllPermissionsAsync()
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync(
            "SELECT id, key, menu_key, label, description FROM assetpulse.permissions ORDER BY menu_key, key");
        return rows.Select(MapPermission).ToList();
    }

    public async Task<List<Permission>> GetPermissionsByRoleAsync(long roleId)
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync(@"
            SELECT p.id, p.key, p.menu_key, p.label, p.description
            FROM assetpulse.permissions p
            JOIN assetpulse.role_permissions rp ON rp.permission_id = p.id
            WHERE rp.role_id = @RoleId",
            new { RoleId = roleId });
        return rows.Select(MapPermission).ToList();
    }

    public async Task SetPermissionsAsync(long roleId, IEnumerable<string> permissionKeys)
    {
        using var conn = CreateConnection();
        var isSystem = await IsSystemRoleAsync(roleId);
        if (isSystem) return;

        await conn.ExecuteAsync(
            "DELETE FROM assetpulse.role_permissions WHERE role_id = @RoleId",
            new { RoleId = roleId });

        foreach (var key in permissionKeys)
        {
            await conn.ExecuteAsync(@"
                INSERT INTO assetpulse.role_permissions (role_id, permission_id)
                SELECT @RoleId, id FROM assetpulse.permissions WHERE key = @Key
                ON CONFLICT DO NOTHING",
                new { RoleId = roleId, Key = key });
        }
    }

    public async Task LogRoleAuditAsync(long actorUserId, string action, string details)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.role_audit_log (actor_user_id, action, details, occurred_on)
            VALUES (@ActorUserId, @Action, @Details, NOW())",
            new { ActorUserId = actorUserId, Action = action, Details = details });
    }

    private static Role Map(dynamic r) => new()
    {
        RoleId      = (long)r.id,
        RoleName    = (string)(r.role_name   ?? ""),
        Description = (string)(r.description ?? ""),
        IsActive    = (bool)(r.is_active     ?? true),
        IsSystem    = (bool)(r.is_system     ?? false),
        CreatedOn   = DateTime.UtcNow
    };

    private static Permission MapPermission(dynamic r) => new()
    {
        PermissionId = (long)r.id,
        Key          = (string)(r.key         ?? ""),
        MenuKey      = (string)(r.menu_key    ?? ""),
        Label        = (string)(r.label       ?? ""),
        Description  = (string)(r.description ?? "")
    };
}
