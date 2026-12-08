using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Domain.Users;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

// Real table: public.roles
// Columns: id (bigint PK), role_code VARCHAR, role_name VARCHAR, is_active BOOLEAN
public class RoleRepository(IConfiguration config) : BaseRepository(config), IRoleRepository
{
    public async Task<List<Role>> GetAllAsync()
    {
        using var conn = CreateConnection();
        var rows = await conn.QueryAsync(
            "SELECT id, role_name, is_active FROM public.roles WHERE is_active = true ORDER BY role_name");
        return rows.Select(Map).ToList();
    }

    public async Task<Role?> GetByIdAsync(long roleId)
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync(
            "SELECT id, role_name, is_active FROM public.roles WHERE id = @Id", new { Id = roleId });
        return row == null ? null : Map(row);
    }

    public async Task<Role?> GetByNameAsync(string roleName)
    {
        using var conn = CreateConnection();
        var row = await conn.QueryFirstOrDefaultAsync(
            "SELECT id, role_name, is_active FROM public.roles WHERE role_name = @RoleName", new { RoleName = roleName });
        return row == null ? null : Map(row);
    }

    private static Role Map(dynamic r) => new()
    {
        RoleId    = (long)r.id,
        RoleName  = (string)(r.role_name ?? ""),
        IsActive  = (bool)(r.is_active ?? true),
        CreatedOn = DateTime.UtcNow
    };
}
