using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Models;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

public class DashboardRepository(IConfiguration config) : BaseRepository(config), IDashboardRepository
{
    public async Task<object> GetExecutiveSummaryAsync(DateTime date)
    {
        using var conn = CreateConnection();
        var sql = @"
            SELECT
                COALESCE(SUM(mi.total),0) AS total_installations,
                COALESCE(SUM(CASE WHEN mi.status='Success' THEN 1 ELSE 0 END),0) AS successful,
                COALESCE(SUM(CASE WHEN mi.status='Failed' THEN 1 ELSE 0 END),0) AS failed,
                COALESCE(SUM(CASE WHEN mi.status='Pending' THEN 1 ELSE 0 END),0) AS pending
            FROM (
                SELECT status, COUNT(*) AS total FROM public.meterinstallation
                WHERE DATE(createdon) = @Date GROUP BY status
            ) mi";
        var summary = await conn.QueryFirstOrDefaultAsync(sql, new { Date = date.Date });

        var mcoSql = @"SELECT COUNT(*) AS total,
            SUM(CASE WHEN status='Success' THEN 1 ELSE 0 END) AS success,
            SUM(CASE WHEN status='Failed' THEN 1 ELSE 0 END) AS failed
            FROM public.initialmastersync WHERE DATE(createdon) = @Date";
        var mco = await conn.QueryFirstOrDefaultAsync(mcoSql, new { Date = date.Date });

        return new { date = date.Date, installations = summary, mco };
    }

    public async Task<object> GetIntegrationSummaryAsync(DateTime from, DateTime to)
    {
        using var conn = CreateConnection();
        var sql = @"
            SELECT DATE(createdon) AS day,
                   COUNT(*) AS total,
                   SUM(CASE WHEN status='Success' THEN 1 ELSE 0 END) AS success,
                   SUM(CASE WHEN status='Failed' THEN 1 ELSE 0 END) AS failed
            FROM public.meterinstallation
            WHERE createdon BETWEEN @From AND @To
            GROUP BY DATE(createdon) ORDER BY day";
        var data = await conn.QueryAsync(sql, new { From = from, To = to });
        return data;
    }

    public async Task<object> GetDailyTrendAsync(DateTime from, DateTime to)
    {
        using var conn = CreateConnection();
        var sql = @"
            SELECT DATE(createdon) AS day, COUNT(*) AS count
            FROM public.meterinstallation
            WHERE createdon BETWEEN @From AND @To
            GROUP BY DATE(createdon) ORDER BY day";
        var data = await conn.QueryAsync(sql, new { From = from, To = to });
        return data;
    }
}

public class ReportRepository(IConfiguration config) : BaseRepository(config), IReportRepository
{
    public async Task<PagedResponse<object>> GetMcoReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var where = "WHERE createdon BETWEEN @From AND @To" + (string.IsNullOrEmpty(status) ? "" : " AND status=@Status");
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM public.initialmastersync {where}", new { From = from, To = to, Status = status });
        var data = await conn.QueryAsync($"SELECT * FROM public.initialmastersync {where} ORDER BY createdon DESC LIMIT @PageSize OFFSET @Offset",
            new { From = from, To = to, Status = status, PageSize = pageSize, Offset = (page - 1) * pageSize });
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<PagedResponse<object>> GetNscReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var where = "WHERE createdon BETWEEN @From AND @To" + (string.IsNullOrEmpty(status) ? "" : " AND status=@Status");
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM public.newserviceconnection {where}", new { From = from, To = to, Status = status });
        var data = await conn.QueryAsync($"SELECT * FROM public.newserviceconnection {where} ORDER BY createdon DESC LIMIT @PageSize OFFSET @Offset",
            new { From = from, To = to, Status = status, PageSize = pageSize, Offset = (page - 1) * pageSize });
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<PagedResponse<object>> GetInitialMasterSyncReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var where = "WHERE createdon BETWEEN @From AND @To" + (string.IsNullOrEmpty(status) ? "" : " AND status=@Status");
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM public.initialmastersync {where}", new { From = from, To = to, Status = status });
        var data = await conn.QueryAsync($"SELECT * FROM public.initialmastersync {where} ORDER BY createdon DESC LIMIT @PageSize OFFSET @Offset",
            new { From = from, To = to, Status = status, PageSize = pageSize, Offset = (page - 1) * pageSize });
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<PagedResponse<object>> GetAttributeChangeReportAsync(DateTime from, DateTime to, string? status, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var where = "WHERE createdon BETWEEN @From AND @To" + (string.IsNullOrEmpty(status) ? "" : " AND status=@Status");
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM public.attributechange {where}", new { From = from, To = to, Status = status });
        var data = await conn.QueryAsync($"SELECT * FROM public.attributechange {where} ORDER BY createdon DESC LIMIT @PageSize OFFSET @Offset",
            new { From = from, To = to, Status = status, PageSize = pageSize, Offset = (page - 1) * pageSize });
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }
}

public class HealthRepository(IConfiguration config) : BaseRepository(config), IHealthRepository
{
    public async Task<List<object>> GetApiHealthStatusAsync()
    {
        using var conn = CreateConnection();
        var data = await conn.QueryAsync("SELECT * FROM assetpulse.api_health_status ORDER BY last_checked DESC");
        return data.Cast<object>().ToList();
    }

    public async Task<List<object>> GetUtilityStatusAsync()
    {
        using var conn = CreateConnection();
        var data = await conn.QueryAsync("SELECT * FROM assetpulse.utility_status ORDER BY utility_name");
        return data.Cast<object>().ToList();
    }

    public async Task<object> GetInfrastructureHealthAsync()
    {
        using var conn = CreateConnection();
        var data = await conn.QueryFirstOrDefaultAsync("SELECT * FROM assetpulse.api_health_status ORDER BY last_checked DESC LIMIT 1");
        return data ?? new { };
    }
}

public class AuditRepository(IConfiguration config) : BaseRepository(config), IAuditRepository
{
    public async Task<PagedResponse<object>> GetAuditLogsAsync(string? module, string? action, DateTime? from, DateTime? to, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var clauses = new List<string>();
        if (!string.IsNullOrEmpty(module)) clauses.Add("module=@Module");
        if (!string.IsNullOrEmpty(action)) clauses.Add("action=@Action");
        if (from.HasValue) clauses.Add("created_date >= @From");
        if (to.HasValue) clauses.Add("created_date <= @To");
        var where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";
        var param = new { Module = module, Action = action, From = from, To = to, PageSize = pageSize, Offset = (page - 1) * pageSize };
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM assetpulse.audit_log {where}", param);
        var data = await conn.QueryAsync($"SELECT * FROM assetpulse.audit_log {where} ORDER BY created_date DESC LIMIT @PageSize OFFSET @Offset", param);
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task<PagedResponse<object>> GetErrorLogsAsync(string? module, string? severity, DateTime? from, DateTime? to, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var clauses = new List<string>();
        if (!string.IsNullOrEmpty(module)) clauses.Add("module=@Module");
        if (!string.IsNullOrEmpty(severity)) clauses.Add("severity=@Severity");
        if (from.HasValue) clauses.Add("occurred_on >= @From");
        if (to.HasValue) clauses.Add("occurred_on <= @To");
        var where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";
        var param = new { Module = module, Severity = severity, From = from, To = to, PageSize = pageSize, Offset = (page - 1) * pageSize };
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM assetpulse.error_log {where}", param);
        var data = await conn.QueryAsync($"SELECT * FROM assetpulse.error_log {where} ORDER BY occurred_on DESC LIMIT @PageSize OFFSET @Offset", param);
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }

    public async Task LogAsync(string correlationId, string apiName, string module, string action, string? request, string? response, string status, string createdBy)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"INSERT INTO assetpulse.audit_log (correlation_id,api_name,module,action,request_json,response_json,status,created_by,created_date)
            VALUES (@CorrelationId,@ApiName,@Module,@Action,@RequestJson,@ResponseJson,@Status,@CreatedBy,@CreatedDate)",
            new { CorrelationId = correlationId, ApiName = apiName, Module = module, Action = action, RequestJson = request, ResponseJson = response, Status = status, CreatedBy = createdBy, CreatedDate = DateTime.UtcNow });
    }

    public async Task LogErrorAsync(string correlationId, string module, string apiName, string exception, string? stackTrace, string severity)
    {
        using var conn = CreateConnection();
        await conn.ExecuteAsync(@"INSERT INTO assetpulse.error_log (correlation_id,module,api_name,exception,stack_trace,severity,occurred_on)
            VALUES (@CorrelationId,@Module,@ApiName,@Exception,@StackTrace,@Severity,@OccurredOn)",
            new { CorrelationId = correlationId, Module = module, ApiName = apiName, Exception = exception, StackTrace = stackTrace, Severity = severity, OccurredOn = DateTime.UtcNow });
    }
}

public class SchedulerRepository(IConfiguration config) : BaseRepository(config), ISchedulerRepository
{
    public async Task<List<object>> GetSchedulerStatusAsync()
    {
        using var conn = CreateConnection();
        var data = await conn.QueryAsync("SELECT * FROM assetpulse.scheduler_execution_status ORDER BY start_time DESC");
        return data.Cast<object>().ToList();
    }

    public async Task<PagedResponse<object>> GetSchedulerHistoryAsync(string? schedulerName, DateTime? from, DateTime? to, int page, int pageSize)
    {
        using var conn = CreateConnection();
        var clauses = new List<string>();
        if (!string.IsNullOrEmpty(schedulerName)) clauses.Add("scheduler_name=@SchedulerName");
        if (from.HasValue) clauses.Add("start_time >= @From");
        if (to.HasValue) clauses.Add("start_time <= @To");
        var where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";
        var param = new { SchedulerName = schedulerName, From = from, To = to, PageSize = pageSize, Offset = (page - 1) * pageSize };
        var total = await conn.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM assetpulse.scheduler_execution_status {where}", param);
        var data = await conn.QueryAsync($"SELECT * FROM assetpulse.scheduler_execution_status {where} ORDER BY start_time DESC LIMIT @PageSize OFFSET @Offset", param);
        return new PagedResponse<object> { Items = data.Cast<object>(), TotalCount = total, Page = page, PageSize = pageSize };
    }
}

public class PerformanceRepository(IConfiguration config) : BaseRepository(config), IPerformanceRepository
{
    public async Task<object> GetApiMetricsAsync(DateTime from, DateTime to)
    {
        using var conn = CreateConnection();
        var data = await conn.QueryAsync("SELECT * FROM assetpulse.api_execution_metrics WHERE recorded_date BETWEEN @From AND @To ORDER BY recorded_date DESC",
            new { From = from, To = to });
        return data;
    }

    public async Task<object> GetThroughputAsync(DateTime from, DateTime to)
    {
        using var conn = CreateConnection();
        var data = await conn.QueryAsync(@"
            SELECT DATE(created_date) AS day, COUNT(*) AS total,
                   SUM(CASE WHEN status='Success' THEN 1 ELSE 0 END) AS success,
                   SUM(CASE WHEN status='Failed' THEN 1 ELSE 0 END) AS failed
            FROM assetpulse.audit_log WHERE created_date BETWEEN @From AND @To
            GROUP BY DATE(created_date) ORDER BY day", new { From = from, To = to });
        return data;
    }
}
