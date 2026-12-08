using GenusPulse.Domain.Users;
using GenusPulse.SharedKernel.Models;

namespace GenusPulse.Application.Common.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username);
    Task<User?> GetByIdAsync(long userId);
    Task<PagedResponse<User>> GetAllAsync(int page, int pageSize, string? search);
    Task<long> CreateAsync(User user);
    Task UpdateAsync(User user);
    Task DeleteAsync(long userId);
    Task UpdateLastLoginAsync(long userId);
    Task UpdatePasswordAsync(long userId, string passwordHash);
}

public interface IRoleRepository
{
    Task<List<Role>> GetAllAsync();
    Task<Role?> GetByIdAsync(long roleId);
    Task<Role?> GetByNameAsync(string roleName);
}

public interface IDashboardRepository
{
    Task<object> GetExecutiveSummaryAsync(DateTime date);
    Task<object> GetIntegrationSummaryAsync(DateTime from, DateTime to);
    Task<object> GetDailyTrendAsync(DateTime from, DateTime to);
}

public interface IReportRepository
{
    Task<PagedResponse<object>> GetMcoReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize);
    Task<PagedResponse<object>> GetNscReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize);
    Task<PagedResponse<object>> GetInitialMasterSyncReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize);
    Task<PagedResponse<object>> GetAttributeChangeReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize);
}

public interface IHealthRepository
{
    Task<List<object>> GetApiHealthStatusAsync();
    Task<List<object>> GetUtilityStatusAsync();
    Task<object> GetInfrastructureHealthAsync();
}

public interface IAuditRepository
{
    Task<PagedResponse<object>> GetAuditLogsAsync(string? module, string? action, DateTime? from, DateTime? to, int page, int pageSize);
    Task<PagedResponse<object>> GetErrorLogsAsync(string? module, string? severity, DateTime? from, DateTime? to, int page, int pageSize);
    Task LogAsync(string correlationId, string apiName, string module, string action, string? request, string? response, string status, string createdBy);
    Task LogErrorAsync(string correlationId, string module, string apiName, string exception, string? stackTrace, string severity);
}

public interface ISchedulerRepository
{
    Task<List<object>> GetSchedulerStatusAsync();
    Task<PagedResponse<object>> GetSchedulerHistoryAsync(string? schedulerName, DateTime? from, DateTime? to, int page, int pageSize);
}

public interface IPerformanceRepository
{
    Task<object> GetApiMetricsAsync(DateTime from, DateTime to);
    Task<object> GetThroughputAsync(DateTime from, DateTime to);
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
