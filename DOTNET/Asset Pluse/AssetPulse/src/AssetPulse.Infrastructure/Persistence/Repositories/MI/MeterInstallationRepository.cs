using AssetPulse.Application.Common.Interfaces;
using Dapper;
using Microsoft.Extensions.Configuration;

namespace AssetPulse.Infrastructure.Persistence.Repositories.MI;

public class MeterInstallationRepository(IConfiguration config)
    : BaseRepository(config), IMeterInstallationRepository
{
    // ── Search via sp_search_meter stored procedure ──────────
    public async Task<(IEnumerable<object> Rows, int TotalCount)> SearchAsync(MiSearchParams p)
    {
        using var conn = CreateConnection();

        /*
         * TODO: When stored procedure is ready, uncomment the block below
         * and remove the raw SQL fallback.
         *
         * var rows = (await conn.QueryAsync(
         *     "SELECT * FROM assetpulse.sp_search_meter(@MeterNo,@ConsumerNo,@Search,@InstallTypes::varchar[]," +
         *     "@DateFrom,@DateTo,@SyncStatus,@Zone,@Circle,@Division,@SubDivision,@Substation,@Lifecycle,@Page,@PageSize)",
         *     new { p.MeterNo, p.ConsumerNo, p.Search, InstallTypes = p.InstallTypes,
         *           p.DateFrom, p.DateTo, p.SyncStatus, p.Zone, p.Circle, p.Division,
         *           p.SubDivision, p.Substation, p.Lifecycle, p.Page, p.PageSize }
         * )).ToList();
         * var total = rows.Count > 0 ? (int)(long)((IDictionary<string,object>)rows[0])["total_count"] : 0;
         * return (rows.Cast<object>(), total);
         */

        // Raw SQL fallback (used until stored procedure is deployed)
        var clauses = new List<string>();
        if (!string.IsNullOrEmpty(p.MeterNo))    clauses.Add("mi.meter_no    ILIKE @MeterNo");
        if (!string.IsNullOrEmpty(p.ConsumerNo)) clauses.Add("mi.consumer_no ILIKE @ConsumerNo");
        if (!string.IsNullOrEmpty(p.Search))     clauses.Add("(mi.consumer_name ILIKE @Search OR mi.dt_code ILIKE @Search OR mi.dt_name ILIKE @Search)");
        if (p.InstallTypes?.Length > 0)          clauses.Add("mi.install_type = ANY(@InstallTypes)");
        if (p.DateFrom.HasValue)                 clauses.Add("mi.installed_on >= @DateFrom");
        if (p.DateTo.HasValue)                   clauses.Add("mi.installed_on <= @DateTo");
        if (!string.IsNullOrEmpty(p.SyncStatus) && p.SyncStatus != "all") clauses.Add("mi.overall_sync_status = @SyncStatus");
        if (!string.IsNullOrEmpty(p.Zone))        clauses.Add("mi.zone         = @Zone");
        if (!string.IsNullOrEmpty(p.Circle))      clauses.Add("mi.circle       = @Circle");
        if (!string.IsNullOrEmpty(p.Division))    clauses.Add("mi.division     = @Division");
        if (!string.IsNullOrEmpty(p.SubDivision)) clauses.Add("mi.sub_division = @SubDivision");
        if (!string.IsNullOrEmpty(p.Substation))  clauses.Add("mi.substation   = @Substation");
        if (!string.IsNullOrEmpty(p.Lifecycle))   clauses.Add("mi.lifecycle_stage = @Lifecycle");

        var where  = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : "";
        var offset = (p.Page - 1) * p.PageSize;

        var countSql = $"SELECT COUNT(*) FROM assetpulse.meter_installation mi {where}";
        var dataSql  = $@"
            SELECT mi.id, mi.meter_no, mi.install_type, mi.consumer_name, mi.consumer_no,
                   mi.dt_code, mi.dt_name, mi.zone, mi.circle, mi.division, mi.sub_division,
                   mi.substation, mi.installed_on, mi.lifecycle_stage, mi.overall_sync_status,
                   mi.last_event, mi.created_by, mi.approved_by, mi.source_channel, mi.created_on
            FROM assetpulse.meter_installation mi
            {where}
            ORDER BY mi.installed_on DESC
            LIMIT @PageSize OFFSET @Offset";

        var param = new
        {
            MeterNo      = string.IsNullOrEmpty(p.MeterNo)    ? null : $"%{p.MeterNo}%",
            ConsumerNo   = string.IsNullOrEmpty(p.ConsumerNo) ? null : $"%{p.ConsumerNo}%",
            Search       = string.IsNullOrEmpty(p.Search)     ? null : $"%{p.Search}%",
            InstallTypes = p.InstallTypes,
            p.DateFrom, p.DateTo, p.SyncStatus,
            p.Zone, p.Circle, p.Division, p.SubDivision, p.Substation, p.Lifecycle,
            PageSize = p.PageSize, Offset = offset
        };

        var total = await conn.ExecuteScalarAsync<int>(countSql, param);
        var rows  = await conn.QueryAsync(dataSql, param);
        return (rows.Cast<object>(), total);
    }

    // ── Detail via raw SQL ───────────────────────────────────
    public async Task<object?> GetDetailAsync(string id)
    {
        using var conn = CreateConnection();
        // TODO: replace with stored procedure call when ready
        // e.g. SELECT * FROM assetpulse.sp_get_mi_detail(@Id)
        const string sql = @"
            SELECT id, meter_no, install_type, consumer_name, consumer_no,
                   dt_code, dt_name, zone, circle, division, sub_division, substation,
                   installed_on, lifecycle_stage, overall_sync_status, last_event,
                   superseded_by_id, created_by, approved_by, source_channel,
                   created_on, last_modified_on
            FROM assetpulse.meter_installation
            WHERE id = @Id";
        return await conn.QueryFirstOrDefaultAsync(sql, new { Id = id });
    }

    public async Task<object?> GetUpdateInfoAsync(string id) => await GetDetailAsync(id);

    // ── Sync matrix via sp_get_retry_status ─────────────────
    public async Task<IEnumerable<object>> GetSyncMatrixAsync(string id)
    {
        using var conn = CreateConnection();
        // TODO: stored procedure sp_get_retry_status(@MiId) — uncomment when deployed
        // var rows = await conn.QueryAsync("SELECT * FROM assetpulse.sp_get_retry_status(@MiId)", new { MiId = id });

        // Raw SQL fallback
        const string sql = @"
            SELECT id, target_system, operation, status,
                   failure_reason, retry_count, retry_limit, last_attempt
            FROM assetpulse.communication_log
            WHERE meter_installation_id = @MiId
            ORDER BY target_system, operation";
        var rows = await conn.QueryAsync(sql, new { MiId = id });
        return rows.Cast<object>();
    }

    // ── Dashboard via sp_get_dashboard ───────────────────────
    public async Task<object> GetDashboardSummaryAsync()
    {
        using var conn = CreateConnection();
        // TODO: stored procedure sp_get_dashboard() — uncomment when deployed
        // return await conn.QueryFirstAsync("SELECT * FROM assetpulse.sp_get_dashboard()");

        // Raw SQL fallback
        const string sql = @"
            SELECT
                COUNT(*)                                                 AS total_installations,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'inventory')   AS inventory_count,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'installed')   AS installed_count,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'replaced')    AS replaced_count,
                COUNT(*) FILTER (WHERE overall_sync_status = 'synced')  AS synced_count,
                COUNT(*) FILTER (WHERE overall_sync_status = 'pending') AS pending_count,
                COUNT(*) FILTER (WHERE overall_sync_status = 'failed')  AS failed_count
            FROM assetpulse.meter_installation";
        return await conn.QueryFirstAsync(sql);
    }

    // ── Lifecycle counts (used by tab badges) ────────────────
    public async Task<(int InventoryCount, int InstalledCount, int ReplacedCount)> GetLifecycleCountsAsync()
    {
        using var conn = CreateConnection();
        const string sql = @"
            SELECT
                COUNT(*) FILTER (WHERE lifecycle_stage = 'inventory') AS inventory_count,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'installed') AS installed_count,
                COUNT(*) FILTER (WHERE lifecycle_stage = 'replaced')  AS replaced_count
            FROM assetpulse.meter_installation";
        dynamic d = await conn.QueryFirstAsync(sql);
        return ((int)d.inventory_count, (int)d.installed_count, (int)d.replaced_count);
    }

    // ── Hierarchy nodes via raw SQL ──────────────────────────
    public async Task<IEnumerable<object>> GetHierarchyNodesAsync(string level, string? parentValue)
    {
        using var conn = CreateConnection();

        var column = level.ToLower() switch
        {
            "zone"        => "zone",
            "circle"      => "circle",
            "division"    => "division",
            "subdivision" => "sub_division",
            "substation"  => "substation",
            _ => throw new ArgumentException($"Unknown hierarchy level: {level}")
        };

        var parentColumn = level.ToLower() switch
        {
            "circle"      => "zone",
            "division"    => "circle",
            "subdivision" => "division",
            "substation"  => "sub_division",
            _             => null
        };

        var where = parentColumn != null && !string.IsNullOrEmpty(parentValue)
            ? $"WHERE {parentColumn} = @ParentValue"
            : string.Empty;

        var sql = $@"
            SELECT DISTINCT {column} AS value, {column} AS label
            FROM assetpulse.meter_installation
            {where}
            ORDER BY {column}";

        var rows = await conn.QueryAsync(sql, new { ParentValue = parentValue });
        return rows.Cast<object>();
    }
}
