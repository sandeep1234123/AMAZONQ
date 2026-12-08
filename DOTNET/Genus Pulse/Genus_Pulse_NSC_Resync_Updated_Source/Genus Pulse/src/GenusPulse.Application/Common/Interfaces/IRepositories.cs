using GenusPulse.Domain.Users;
using GenusPulse.Application.MeterInstallation.DTOs;
using GenusPulse.SharedKernel.Models;

namespace GenusPulse.Application.Common.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByIdAsync(long userId);
    Task<PagedResponse<User>> GetAllAsync(int page, int pageSize, string? search);
    Task<long> CreateAsync(User user);
    Task UpdateAsync(User user);
    Task DeactivateAsync(long userId);
    Task UpdateLastLoginAsync(long userId);
    Task UpdatePasswordAsync(long userId, string passwordHash, bool mustChangePassword = false);
    Task<bool> ExistsAsync(string username);
    Task AssignRoleAsync(long userId, long roleId);
}

public interface IRoleRepository
{
    Task<List<Role>> GetAllAsync();
    Task<Role?> GetByIdAsync(long roleId);
    Task<Role?> GetByNameAsync(string roleName);
    Task<long> CreateAsync(Role role);
    Task UpdateAsync(Role role);
    Task DeleteAsync(long roleId);
    Task<bool> IsInUseAsync(long roleId);
    Task<bool> IsSystemRoleAsync(long roleId);
    Task<List<Permission>> GetAllPermissionsAsync();
    Task<List<Permission>> GetPermissionsByRoleAsync(long roleId);
    Task SetPermissionsAsync(long roleId, IEnumerable<string> permissionKeys);
    Task LogRoleAuditAsync(long actorUserId, string action, string details);
}

public interface IDashboardRepository
{
    Task<object> GetMiSummaryAsync();
    Task<IEnumerable<MeterTrackerStatusCountDto>> GetStatusOverviewAsync();
}

public interface IMeterInstallationRepository
{
    Task<(IEnumerable<object> Rows, int TotalCount)> SearchAsync(MiSearchParams p);
    Task<object?> GetDetailAsync(string id);
    Task<object?> GetUpdateInfoAsync(string id);
    Task<IEnumerable<object>> GetSyncMatrixAsync(string id);
    Task<(int InventoryCount, int InstalledCount, int ReplacedCount)> GetLifecycleCountsAsync();
    Task<object> GetDashboardSummaryAsync();
    Task<IEnumerable<object>> GetHierarchyNodesAsync(string level, string? parentValue);
    Task<(IEnumerable<MeterTrackerRowDto> Rows, int TotalCount)> SearchTrackerAsync(MeterTrackerSearchParams p);
    Task<IEnumerable<MeterTrackerStatusCountDto>> GetTrackerDashboardOverviewAsync();
    Task<IEnumerable<MeterTrackerInstallationTypeCountDto>> GetTrackerInstallationTypeCountsAsync();
    Task<IEnumerable<HierarchyNodeDto>> GetTrackerHierarchyNodesAsync(string level, string? parentValue);
    Task<string?> GetProjectNameAsync();
    Task<byte[]> ExportTrackerToExcelAsync(MeterTrackerSearchParams p);
}

public interface ICommunicationLogRepository
{
    Task<object?> GetPayloadAsync(string miId, string targetSystem, string operation);
    Task<string> RetrySyncAsync(string miId, string targetSystem, string operation, string retriedBy);
    Task<IEnumerable<object>> GetRetryHistoryAsync(string miId);
}

public record MiSearchParams(
    string? MeterNo, string? ConsumerNo, string? Search,
    string[]? InstallTypes, DateTime? DateFrom, DateTime? DateTo,
    string? SyncStatus, string? Zone, string? Circle, string? Division,
    string? SubDivision, string? Substation, string? Lifecycle,
    int Page, int PageSize
);

public record MeterTrackerSearchParams(
    string? MeterNo,
    string? ConsumerNo,
    string? Search,
    string[]? InstallTypes,
    DateTime? DateFrom,
    DateTime? DateTo,
    string? Status,
    string? L1,
    string? L2,
    string? L3,
    string? L4,
    string? L5,
    int Page,
    int PageSize
);


public interface INscResyncRepository
{
    Task<IReadOnlyList<GenusPulse.Application.NscResync.NscResyncRowDto>> SearchAsync(string[] applicationIds, CancellationToken cancellationToken);
    Task<GenusPulse.Application.NscResync.NscRepushResultDto> RepushAsync(string[] applicationIds, string requestedBy, CancellationToken cancellationToken);
}
