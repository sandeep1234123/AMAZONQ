using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.MeterInstallation.DTOs;
using ClosedXML.Excel;
using Dapper;

namespace GenusPulse.Infrastructure.Persistence.Repositories.MI;

public class MeterInstallationRepository(DatabaseConnectionFactory connectionFactory)
    : BaseRepository(connectionFactory), IMeterInstallationRepository
{
    private const string TrackerInstallTypeKey = @"
        CASE UPPER(BTRIM(u.install_type::text))
            WHEN 'DT METER' THEN 'DT'
            WHEN 'FEEDER METER' THEN 'FEEDER'
            WHEN 'HTCT METER' THEN 'HTCT'
            WHEN 'LTCT METER' THEN 'LTCT'
            WHEN 'WC METER' THEN 'WC'
            ELSE UPPER(BTRIM(u.install_type::text))
        END";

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

    // ── Legacy application-table summary ─────────────────────
    public async Task<object> GetDashboardSummaryAsync()
    {
        using var conn = CreateConnection();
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

    public async Task<(IEnumerable<MeterTrackerRowDto> Rows, int TotalCount)> SearchTrackerAsync(
        MeterTrackerSearchParams p)
    {
        using var conn = CreateConnection();
        var (where, parameters) = BuildTrackerFilter(p);
        var uniqueRows = BuildUniqueTrackerCte(where);
        var total = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(DISTINCT BTRIM(u.meter_no::text)) FROM public.v_meter_tracker_unified u {where}",
            parameters);
        var rows = await conn.QueryAsync<TrackerRowData>(
            $@"{uniqueRows}
               SELECT {TrackerColumns}
               FROM ranked u
               WHERE u.duplicate_rank = 1
               ORDER BY u.action_date DESC NULLS LAST, u.meter_no
               LIMIT @PageSize OFFSET @Offset",
            new
            {
                parameters.MeterNo,
                parameters.ConsumerNo,
                parameters.Search,
                parameters.InstallTypes,
                parameters.DateFrom,
                parameters.DateTo,
                parameters.Status,
                parameters.L1,
                parameters.L2,
                parameters.L3,
                parameters.L4,
                parameters.L5,
                p.PageSize,
                Offset = (long)(p.Page - 1) * p.PageSize
            });

        return (rows.Select(MapTrackerRow).ToList(), total);
    }

    public async Task<IEnumerable<MeterTrackerStatusCountDto>> GetTrackerDashboardOverviewAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<MeterTrackerStatusCountDto>(
            @"WITH ranked AS
              (
                  SELECT
                      u.meter_no,
                      BTRIM(u.mtrstatus::text) AS status_name,
                      ROW_NUMBER() OVER
                      (
                          PARTITION BY BTRIM(u.meter_no::text)
                          ORDER BY " + TrackerDedupOrder + @"
                      ) AS duplicate_rank
                  FROM public.v_meter_tracker_unified u
                  WHERE NULLIF(BTRIM(u.meter_no::text), '') IS NOT NULL
              ),
              master_statuses AS
              (
                  SELECT DISTINCT ON (LOWER(BTRIM(ms.mtrstatus::text)))
                      BTRIM(ms.mtrstatus::text) AS status_name
                  FROM public.meterstatus ms
                  WHERE ms.mtrstatus IS NOT NULL
                    AND BTRIM(ms.mtrstatus::text) <> ''
                  ORDER BY LOWER(BTRIM(ms.mtrstatus::text)),
                           BTRIM(ms.mtrstatus::text)
              ),
              ordered_statuses AS
              (
                  SELECT
                      status_name,
                      ROW_NUMBER() OVER
                      (
                          ORDER BY
                              CASE LOWER(status_name)
                                  WHEN 'inventory' THEN 1
                                  WHEN 'installed' THEN 2
                                  ELSE 3
                              END,
                              status_name
                      )::INT AS display_order
                  FROM master_statuses
              ),
              actual_counts AS
              (
                  SELECT
                      LOWER(BTRIM(status_name)) AS status_key,
                      COUNT(*) AS total_count
                  FROM ranked
                  WHERE duplicate_rank = 1
                    AND NULLIF(BTRIM(status_name), '') IS NOT NULL
                  GROUP BY LOWER(BTRIM(status_name))
              )
              SELECT
                  o.display_order,
                  o.status_name,
                  COALESCE(c.total_count, 0)::BIGINT AS total_count
              FROM ordered_statuses o
              LEFT JOIN actual_counts c
                  ON c.status_key = LOWER(BTRIM(o.status_name))
              ORDER BY o.display_order");
    }

    public async Task<IEnumerable<MeterTrackerInstallationTypeCountDto>>
        GetTrackerInstallationTypeCountsAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryAsync<MeterTrackerInstallationTypeCountDto>(
            @"SELECT
                  CASE UPPER(BTRIM(instltype::text))
                      WHEN 'DT METER' THEN 'DT'
                      WHEN 'FEEDER METER' THEN 'FEEDER'
                      WHEN 'HTCT METER' THEN 'HTCT'
                      WHEN 'LTCT METER' THEN 'LTCT'
                      WHEN 'WC METER' THEN 'WC'
                      ELSE UPPER(BTRIM(instltype::text))
                  END AS ""InstallType"",
                  COUNT(*) AS ""TotalCount""
              FROM public.meterinstallation
              WHERE NULLIF(BTRIM(instltype::text), '') IS NOT NULL
              GROUP BY CASE UPPER(BTRIM(instltype::text))
                           WHEN 'DT METER' THEN 'DT'
                           WHEN 'FEEDER METER' THEN 'FEEDER'
                           WHEN 'HTCT METER' THEN 'HTCT'
                           WHEN 'LTCT METER' THEN 'LTCT'
                           WHEN 'WC METER' THEN 'WC'
                           ELSE UPPER(BTRIM(instltype::text))
                       END
              ORDER BY ""InstallType""");
    }

    public async Task<IEnumerable<HierarchyNodeDto>> GetTrackerHierarchyNodesAsync(
        string level, string? parentValue)
    {
        var normalizedLevel = level.Trim().ToLowerInvariant();
        var levelNumber = normalizedLevel switch
        {
            "l1" => 1,
            "l2" => 2,
            "l3" => 3,
            "l4" => 4,
            "l5" => 5,
            _ => throw new ArgumentException($"Unknown hierarchy level: {level}")
        };
        var valueColumn = $"l{levelNumber}";
        var labelColumn = $"{valueColumn}_name";
        var parentFilter = levelNumber > 1 && !string.IsNullOrWhiteSpace(parentValue)
            ? $"AND u.l{levelNumber - 1}::text = @ParentValue"
            : string.Empty;

        using var conn = CreateConnection();
        return await conn.QueryAsync<HierarchyNodeDto>(
            $@"SELECT DISTINCT {valueColumn}::text AS value,
                      COALESCE(NULLIF({labelColumn}::text, ''), {valueColumn}::text) AS label
               FROM public.v_meter_tracker_unified u
               WHERE NULLIF(BTRIM({valueColumn}::text), '') IS NOT NULL
                 {parentFilter}
               ORDER BY label",
            new { ParentValue = parentValue });
    }

    public async Task<string?> GetProjectNameAsync()
    {
        using var conn = CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<string>(
            @"SELECT NULLIF(BTRIM(prjctname::text), '')
              FROM public.project
              WHERE NULLIF(BTRIM(prjctname::text), '') IS NOT NULL
              LIMIT 1");
    }

    public async Task<byte[]> ExportTrackerToExcelAsync(MeterTrackerSearchParams p)
    {
        using var conn = CreateConnection();
        var (where, parameters) = BuildTrackerFilter(p);
        var uniqueRows = BuildUniqueTrackerCte(where);
        var rows = (await conn.QueryAsync<TrackerRowData>(
            $@"{uniqueRows}
               SELECT {TrackerColumns}
               FROM ranked u
               WHERE u.duplicate_rank = 1
               ORDER BY u.action_date DESC NULLS LAST, u.meter_no
               LIMIT @ExportLimit",
            new
            {
                parameters.MeterNo,
                parameters.ConsumerNo,
                parameters.Search,
                parameters.InstallTypes,
                parameters.DateFrom,
                parameters.DateTo,
                parameters.Status,
                parameters.L1,
                parameters.L2,
                parameters.L3,
                parameters.L4,
                parameters.L5,
                ExportLimit = 100_000
            })).ToList();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Meter Tracker");
        var headers = new[]
        {
            "Meter No", "Consumer No", "Consumer Name", "Install Type", "Meter Status",
            "Data Source", "Action Date",
            "L1 Code", "L1 Name", "L2 Code", "L2 Name", "L3 Code", "L3 Name",
            "L4 Code", "L4 Name", "L5 Code", "L5 Name",
            "Substation Code", "Substation Name", "Feeder Code", "Feeder Name",
            "DT Code", "DT Name", "Sync Date", "Sync Remarks"
        };

        for (var column = 0; column < headers.Length; column++)
        {
            worksheet.Cell(1, column + 1).Value = headers[column];
        }

        var headerRange = worksheet.Range(1, 1, 1, headers.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");

        var rowNumber = 2;
        foreach (var item in rows)
        {
            var column = 1;
            SetText(worksheet.Cell(rowNumber, column++), item.MeterNo);
            SetText(worksheet.Cell(rowNumber, column++), item.ConsumerNo);
            SetText(worksheet.Cell(rowNumber, column++), item.ConsumerName);
            SetText(worksheet.Cell(rowNumber, column++), item.InstallType);
            SetText(worksheet.Cell(rowNumber, column++), item.MeterStatus);
            SetText(worksheet.Cell(rowNumber, column++), item.DataSource);
            SetDate(worksheet.Cell(rowNumber, column++), item.ActionDate);
            SetText(worksheet.Cell(rowNumber, column++), item.L1);
            SetText(worksheet.Cell(rowNumber, column++), item.L1Name);
            SetText(worksheet.Cell(rowNumber, column++), item.L2);
            SetText(worksheet.Cell(rowNumber, column++), item.L2Name);
            SetText(worksheet.Cell(rowNumber, column++), item.L3);
            SetText(worksheet.Cell(rowNumber, column++), item.L3Name);
            SetText(worksheet.Cell(rowNumber, column++), item.L4);
            SetText(worksheet.Cell(rowNumber, column++), item.L4Name);
            SetText(worksheet.Cell(rowNumber, column++), item.L5);
            SetText(worksheet.Cell(rowNumber, column++), item.L5Name);
            SetText(worksheet.Cell(rowNumber, column++), item.SubstationCode);
            SetText(worksheet.Cell(rowNumber, column++), item.SubstationName);
            SetText(worksheet.Cell(rowNumber, column++), item.FeederCode);
            SetText(worksheet.Cell(rowNumber, column++), item.FeederName);
            SetText(worksheet.Cell(rowNumber, column++), item.DtCode);
            SetText(worksheet.Cell(rowNumber, column++), item.DtName);
            SetDate(worksheet.Cell(rowNumber, column++), item.SyncDate);
            SetText(worksheet.Cell(rowNumber, column), item.SyncRemarks);
            rowNumber++;
        }

        worksheet.SheetView.FreezeRows(1);
        worksheet.RangeUsed()?.SetAutoFilter();
        worksheet.Columns(1, headers.Length).Width = 18;
        worksheet.Column(headers.Length).Width = 40;
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private const string TrackerDedupOrder = @"
        u.action_date DESC NULLS LAST,
        CASE UPPER(BTRIM(u.data_source::text))
            WHEN 'INSTALLED' THEN 1
            WHEN 'INVENTORY' THEN 2
            ELSE 3
        END,
        u.createddate DESC NULLS LAST,
        u.id,
        COALESCE(u.l1_name::text, ''),
        COALESCE(u.l2_name::text, ''),
        COALESCE(u.l3_name::text, ''),
        COALESCE(u.l4_name::text, ''),
        COALESCE(u.l5_name::text, '')";

    private const string TrackerColumns = @"
        u.id::text AS id,
        u.meter_no,
        u.consumer_no,
        u.consumer_name,
        u.install_type,
        u.mtrstatus AS meter_status,
        u.data_source,
        u.action_date,
        u.l1::text AS l1, u.l1_name, u.l2::text AS l2, u.l2_name,
        u.l3::text AS l3, u.l3_name, u.l4::text AS l4, u.l4_name,
        u.l5::text AS l5, u.l5_name,
        u.substationcode, u.substationname,
        u.feedercode, u.feedername,
        u.dtcode, u.dtname,
        u.sync_date, u.sync_remarks";

    private static string BuildUniqueTrackerCte(string where) =>
        $@"WITH ranked AS
        (
            SELECT
                u.*,
                ROW_NUMBER() OVER
                (
                    PARTITION BY BTRIM(u.meter_no::text)
                    ORDER BY {TrackerDedupOrder}
                ) AS duplicate_rank
            FROM public.v_meter_tracker_unified u
            {where}
        )";

    private static (string Where, TrackerFilterParameters Parameters) BuildTrackerFilter(
        MeterTrackerSearchParams p)
    {
        var installTypes = p.InstallTypes?
            .Where(type => !string.IsNullOrWhiteSpace(type))
            .Select(NormalizeInstallType)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var clauses = new List<string> { "NULLIF(BTRIM(u.meter_no::text), '') IS NOT NULL" };
        if (!string.IsNullOrWhiteSpace(p.MeterNo)) clauses.Add("u.meter_no ILIKE @MeterNo");
        if (!string.IsNullOrWhiteSpace(p.ConsumerNo)) clauses.Add("u.consumer_no ILIKE @ConsumerNo");
        if (!string.IsNullOrWhiteSpace(p.Search))
        {
            clauses.Add(@"(
                u.meter_no ILIKE @Search OR u.consumer_no ILIKE @Search OR
                u.consumer_name ILIKE @Search OR u.substationname ILIKE @Search OR
                u.feedername ILIKE @Search OR u.dtname ILIKE @Search OR
                u.substationcode ILIKE @Search OR u.feedercode ILIKE @Search OR
                u.dtcode ILIKE @Search OR u.l1_name ILIKE @Search OR
                u.l2_name ILIKE @Search OR u.l3_name ILIKE @Search OR
                u.l4_name ILIKE @Search OR u.l5_name ILIKE @Search OR
                u.l1::text ILIKE @Search OR u.l2::text ILIKE @Search OR
                u.l3::text ILIKE @Search OR u.l4::text ILIKE @Search OR
                u.l5::text ILIKE @Search
            )");
        }

        if (installTypes?.Length > 0)
            clauses.Add($"{TrackerInstallTypeKey} = ANY(@InstallTypes)");
        if (p.DateFrom.HasValue) clauses.Add("u.action_date >= @DateFrom");
        if (p.DateTo.HasValue) clauses.Add("u.action_date < @DateTo");
        if (!string.IsNullOrWhiteSpace(p.Status))
            clauses.Add("LOWER(BTRIM(u.mtrstatus::text)) = LOWER(BTRIM(@Status))");
        if (!string.IsNullOrWhiteSpace(p.L1)) clauses.Add("u.l1::text = @L1");
        if (!string.IsNullOrWhiteSpace(p.L2)) clauses.Add("u.l2::text = @L2");
        if (!string.IsNullOrWhiteSpace(p.L3)) clauses.Add("u.l3::text = @L3");
        if (!string.IsNullOrWhiteSpace(p.L4)) clauses.Add("u.l4::text = @L4");
        if (!string.IsNullOrWhiteSpace(p.L5)) clauses.Add("u.l5::text = @L5");

        var where = clauses.Count > 0 ? "WHERE " + string.Join(" AND ", clauses) : string.Empty;
        return (where, new TrackerFilterParameters(
            string.IsNullOrWhiteSpace(p.MeterNo) ? null : $"%{p.MeterNo.Trim()}%",
            string.IsNullOrWhiteSpace(p.ConsumerNo) ? null : $"%{p.ConsumerNo.Trim()}%",
            string.IsNullOrWhiteSpace(p.Search) ? null : $"%{p.Search.Trim()}%",
            installTypes,
            p.DateFrom?.Date,
            p.DateTo?.Date.AddDays(1),
            p.Status,
            p.L1,
            p.L2,
            p.L3,
            p.L4,
            p.L5));
    }

    private static string NormalizeInstallType(string type) =>
        type.Trim().ToUpperInvariant() switch
        {
            "DT METER" => "DT",
            "FEEDER METER" => "FEEDER",
            "HTCT METER" => "HTCT",
            "LTCT METER" => "LTCT",
            "WC METER" => "WC",
            var normalized => normalized
        };

    private static MeterTrackerRowDto MapTrackerRow(TrackerRowData row) =>
        new(
            row.Id,
            row.MeterNo,
            row.ConsumerNo,
            row.ConsumerName,
            row.InstallType,
            row.MeterStatus,
            row.DataSource,
            row.ActionDate,
            new MeterTrackerHierarchyDto(
                row.L1, row.L1Name, row.L2, row.L2Name, row.L3, row.L3Name,
                row.L4, row.L4Name, row.L5, row.L5Name),
            row.SubstationCode,
            row.SubstationName,
            row.FeederCode,
            row.FeederName,
            row.DtCode,
            row.DtName,
            row.SyncDate,
            row.SyncRemarks);

    private static void SetText(IXLCell cell, string? value) =>
        cell.SetValue(value ?? string.Empty);

    private static void SetDate(IXLCell cell, DateTime? value)
    {
        if (value.HasValue)
        {
            cell.SetValue(value.Value);
            cell.Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
        }
    }

    private sealed class TrackerRowData
    {
        public string Id { get; set; } = string.Empty;
        public string MeterNo { get; set; } = string.Empty;
        public string? ConsumerNo { get; set; }
        public string? ConsumerName { get; set; }
        public string? InstallType { get; set; }
        public string MeterStatus { get; set; } = string.Empty;
        public string DataSource { get; set; } = string.Empty;
        public DateTime? ActionDate { get; set; }
        public string? L1 { get; set; }
        public string? L1Name { get; set; }
        public string? L2 { get; set; }
        public string? L2Name { get; set; }
        public string? L3 { get; set; }
        public string? L3Name { get; set; }
        public string? L4 { get; set; }
        public string? L4Name { get; set; }
        public string? L5 { get; set; }
        public string? L5Name { get; set; }
        public string? SubstationCode { get; set; }
        public string? SubstationName { get; set; }
        public string? FeederCode { get; set; }
        public string? FeederName { get; set; }
        public string? DtCode { get; set; }
        public string? DtName { get; set; }
        public DateTime? SyncDate { get; set; }
        public string? SyncRemarks { get; set; }
    }

    private sealed record TrackerFilterParameters(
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
        string? L5);
}
