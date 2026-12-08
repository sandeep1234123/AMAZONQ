namespace GenusPulse.Domain.Users;

public class User
{
    public long UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = true;
    public DateTime? LastLogin { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public List<UserRole> UserRoles { get; set; } = [];
}

public class Role
{
    public long RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsSystem { get; set; } = false;   // system roles cannot be deleted or have permissions removed
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public List<RolePermission> RolePermissions { get; set; } = [];
}

public class UserRole
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long RoleId { get; set; }
    public DateTime AssignedOn { get; set; } = DateTime.UtcNow;
    public Role? Role { get; set; }
}

public class Permission
{
    public long PermissionId { get; set; }
    public string Key { get; set; } = string.Empty;       // e.g. "metertracker:read"
    public string MenuKey { get; set; } = string.Empty;   // e.g. "metertracker"
    public string Label { get; set; } = string.Empty;     // e.g. "Read"
    public string Description { get; set; } = string.Empty;
}

public class RolePermission
{
    public long Id { get; set; }
    public long RoleId { get; set; }
    public long PermissionId { get; set; }
    public Permission? Permission { get; set; }
}

public class RoleAuditLog
{
    public long Id { get; set; }
    public long ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;
}
