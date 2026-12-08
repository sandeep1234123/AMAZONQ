using AssetPulse.Application.Common.Interfaces;
using AssetPulse.Domain.Users;
using AssetPulse.SharedKernel.Models;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace AssetPulse.Infrastructure.Persistence.Repositories;

public class UserRepository(IConfiguration config) : BaseRepository(config), IUserRepository
{
    private const string SelectCols = @"
        u.id                                                          AS userid,
        u.user_name                                                   AS username,
        COALESCE(u.login_password, '')                                AS passwordhash,
        TRIM(COALESCE(u.first_name,'') || ' ' || COALESCE(u.last_name,'')) AS fullname,
        COALESCE(u.email, '')                                         AS email,
        u.is_active                                                   AS isactive,
        COALESCE(u.must_change_password, false)                       AS mustchangepassword,
        u.last_login                                                  AS lastlogin,
        u.created_date                                                AS createdon,
        ur.id                                                         AS urid,
        ur.role_id                                                    AS urroleid,
        r.id                                                          AS roleid,
        r.role_name                                                   AS rolename,
        COALESCE(r.is_system, false)                                  AS roleissystem,
        r.is_active                                                   AS roleisactive";

    private const string Joins = @"
        LEFT JOIN assetpulse.user_roles ur ON ur.user_id = u.id AND ur.is_deleted = false
        LEFT JOIN assetpulse.roles r       ON r.id = ur.role_id  AND r.is_active  = true";

    public async Task<User?> GetByUsernameAsync(string username)
    {
        using var conn = CreateConnection();
        var sql = $@"SELECT {SelectCols} FROM assetpulse.users u {Joins}
                     WHERE u.user_name = @Username AND u.is_active = true AND u.is_deleted = false";
        return await QuerySingleUserAsync(conn, sql, new { Username = username });
    }

    public async Task<User?> GetByIdAsync(long userId)
    {
        using var conn = CreateConnection();
        var sql = $@"SELECT {SelectCols} FROM assetpulse.users u {Joins}
                     WHERE u.id = @UserId AND u.is_deleted = false";
        return await QuerySingleUserAsync(conn, sql, new { UserId = userId });
    }

    public async Task<PagedResponse<User>> GetAllAsync(int page, int pageSize, string? search)
    {
        using var conn = CreateConnection();
        var offset = (page - 1) * pageSize;
        var where = string.IsNullOrWhiteSpace(search)
            ? "WHERE u.is_deleted = false"
            : "WHERE u.is_deleted = false AND (u.user_name ILIKE @Search OR u.first_name ILIKE @Search OR u.email ILIKE @Search)";

        var param = new { Search = $"%{search}%", PageSize = pageSize, Offset = offset };
        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(DISTINCT u.id) FROM assetpulse.users u {where}", param);

        var sql = $@"SELECT {SelectCols} FROM assetpulse.users u {Joins}
                     {where} ORDER BY u.created_date DESC LIMIT @PageSize OFFSET @Offset";

        var dict = new Dictionary<long, User>();
        var rows = await conn.QueryAsync<dynamic>(sql, param);
        foreach (var row in rows) MapRow(row, dict);

        return new PagedResponse<User> { Items = dict.Values, TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<long> CreateAsync(User user)
    {
        using var conn = CreateConnection();
        var parts = user.FullName.Trim().Split(' ', 2);
        return await conn.ExecuteScalarAsync<long>(@"
            INSERT INTO assetpulse.users (user_name, login_password, first_name, last_name, email,
                                          is_active, is_deleted, must_change_password, created_date)
            VALUES (@Username, @Password, @FirstName, @LastName, @Email, true, false, true, NOW())
            RETURNING id",
            new { user.Username, Password = user.PasswordHash,
                  FirstName = parts[0], LastName = parts.Length > 1 ? parts[1] : "", user.Email });
    }

    public async Task UpdateAsync(User user)
    {
        using var conn = CreateConnection();
        var parts = user.FullName.Trim().Split(' ', 2);
        await conn.ExecuteAsync(@"
            UPDATE assetpulse.users
            SET first_name = @FirstName, last_name = @LastName, email = @Email,
                is_active = @IsActive, updated_date = NOW()
            WHERE id = @UserId",
            new { FirstName = parts[0], LastName = parts.Length > 1 ? parts[1] : "",
                  user.Email, user.IsActive, user.UserId });
    }

    public async Task DeactivateAsync(long userId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE assetpulse.users SET is_active = false, updated_date = NOW() WHERE id = @UserId",
            new { UserId = userId });
    }

    public async Task UpdateLastLoginAsync(long userId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE assetpulse.users SET last_login = NOW() WHERE id = @UserId",
            new { UserId = userId });
    }

    public async Task UpdatePasswordAsync(long userId, string passwordHash, bool mustChangePassword = false)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE assetpulse.users SET login_password = @Password, must_change_password = @MustChange, updated_date = NOW() WHERE id = @UserId",
            new { Password = passwordHash, MustChange = mustChangePassword, UserId = userId });
    }

    public async Task<bool> ExistsAsync(string username)
    {
        using var conn = CreateConnection();
        return await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM assetpulse.users WHERE user_name = @Username AND is_deleted = false)",
            new { Username = username });
    }

    public async Task AssignRoleAsync(long userId, long roleId)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(
            "UPDATE assetpulse.user_roles SET is_deleted = true WHERE user_id = @UserId",
            new { UserId = userId });
        await conn.ExecuteAsync(@"
            INSERT INTO assetpulse.user_roles (user_id, role_id, is_deleted, created_at)
            VALUES (@UserId, @RoleId, false, NOW())",
            new { UserId = userId, RoleId = roleId });
    }

    private static async Task<User?> QuerySingleUserAsync(
        System.Data.IDbConnection conn, string sql, object param)
    {
        var dict = new Dictionary<long, User>();
        var rows = await conn.QueryAsync<dynamic>(sql, param);
        foreach (var row in rows) MapRow(row, dict);
        return dict.Values.FirstOrDefault();
    }

    private static void MapRow(dynamic row, Dictionary<long, User> dict)
    {
        long uid = (long)row.userid;
        if (!dict.TryGetValue(uid, out var user))
        {
            user = new User
            {
                UserId             = uid,
                Username           = (string)(row.username     ?? ""),
                PasswordHash       = (string)(row.passwordhash ?? ""),
                FullName           = (string)(row.fullname     ?? ""),
                Email              = (string)(row.email        ?? ""),
                Mobile             = "",
                IsActive           = (bool)(row.isactive       ?? true),
                MustChangePassword = (bool)(row.mustchangepassword ?? false),
                LastLogin          = row.lastlogin  as DateTime?,
                CreatedOn          = row.createdon is DateTime dt ? dt : DateTime.UtcNow,
                UserRoles          = []
            };
            dict[uid] = user;
        }

        if (row.urid != null)
        {
            long roleId = (long)(row.roleid ?? 0L);
            if (roleId > 0 && !user.UserRoles.Any(r => r.RoleId == roleId))
            {
                user.UserRoles.Add(new UserRole
                {
                    Id         = (long)(row.urid ?? 0L),
                    UserId     = uid,
                    RoleId     = roleId,
                    AssignedOn = DateTime.UtcNow,
                    Role       = new Role
                    {
                        RoleId   = roleId,
                        RoleName = (string)(row.rolename   ?? "Viewer"),
                        IsSystem = (bool)(row.roleissystem ?? false),
                        IsActive = (bool)(row.roleisactive ?? true)
                    }
                });
            }
        }
    }
}
