
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.MeterInventory;
using ClosedXML.Excel;
using Dapper;
using Npgsql;
using System.Text.Json;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

public sealed class MeterInventoryRepository(
    DatabaseConnectionFactory connectionFactory)
    : BaseRepository(connectionFactory), IMeterInventoryRepository
{
    private const string SearchSql = @"
WITH input AS
(
    SELECT DISTINCT trim(x) AS meter_no
    FROM unnest(@MeterNumbers::varchar[]) x
    WHERE trim(x) <> ''
),
old_meter AS
(
    SELECT
        i.meter_no,
        MIN(od.mtrno) AS old_meter_no,
        COUNT(od.newmtrno) > 0 AS has_old_meter_details,
        COUNT(od.mtrno)::bigint AS old_meter_count,
        STRING_AGG(DISTINCT od.mtrno, ', ') AS old_meter_numbers,
        COUNT(od.newmtrno)::bigint AS new_meter_count,
        CASE
            WHEN COUNT(od.newmtrno) = 0 THEN NULL
            ELSE 'Found (newmtrno = ' ||
                STRING_AGG(DISTINCT od.newmtrno, ', ') || ')'
        END AS new_meter_details
    FROM input i
    LEFT JOIN public.oldmeterdetails od
        ON od.newmtrno = i.meter_no
    GROUP BY i.meter_no
),
related_meters AS
(
    SELECT i.meter_no, i.meter_no AS related_meter_no
    FROM input i

    UNION ALL

    SELECT om.meter_no, om.old_meter_no
    FROM old_meter om
    WHERE om.old_meter_no IS NOT NULL
      AND om.old_meter_no <> om.meter_no
),
meter_installation_summary AS
(
    SELECT
        i.meter_no,
        (ARRAY_AGG(mi.consumno::text))[1] AS consumer_no,
        COUNT(mi.mtrno) > 0 AS has_meter_installation,
        COUNT(mi.mtrno)::bigint AS record_count,
        string_agg(DISTINCT
            'Consumer: ' || COALESCE(mi.consumno::text, '') ||
            ', Type: ' || COALESCE(mi.instltype::text, ''),
            '; ') AS details,
        COALESCE(
            (ARRAY_AGG(COALESCE(
                (mi.extension::jsonb ->> 'isSMToSM')::boolean,
                FALSE
            )))[1],
            FALSE
        ) AS is_sm_to_sm
    FROM input i
    LEFT JOIN public.meterinstallation mi
        ON mi.mtrno = i.meter_no
    GROUP BY i.meter_no
),
meter_summary AS
(
    SELECT
        i.meter_no,
        (ARRAY_AGG(mt.mtrstatus::text))[1] AS current_status,
        COUNT(mt.mtrno)::bigint AS record_count,
        string_agg(DISTINCT
            'Current Status: ' || COALESCE(mt.mtrstatus, ''),
            ', ') AS details
    FROM input i
    LEFT JOIN public.meter mt
        ON mt.mtrno = i.meter_no
    GROUP BY i.meter_no
),
meter_status_ranked AS
(
    SELECT
        ms.mtrno,
        COUNT(*) OVER (PARTITION BY ms.mtrno) AS record_count,
        ms.mtrstatus::text AS latest_meter_status,
        ROW_NUMBER() OVER (
            PARTITION BY ms.mtrno
            ORDER BY ms.createddate DESC NULLS LAST
        ) AS status_rank
    FROM input i
    JOIN public.meterstatus ms
        ON ms.mtrno = i.meter_no
),
meter_status_summary AS
(
    SELECT
        msr.mtrno,
        msr.record_count,
        msr.latest_meter_status
    FROM meter_status_ranked msr
    WHERE msr.status_rank = 1
),
meter_info AS
(
    SELECT
        i.meter_no,
        om.old_meter_no,
        ins.consumer_no,
        mt.current_status,
        ins.has_meter_installation,
        om.has_old_meter_details,
        om.old_meter_count,
        om.old_meter_numbers,
        om.new_meter_count,
        om.new_meter_details,
        status.latest_meter_status,
        ins.is_sm_to_sm
    FROM input i
    LEFT JOIN old_meter om
        ON om.meter_no = i.meter_no
    LEFT JOIN meter_installation_summary ins
        ON ins.meter_no = i.meter_no
    LEFT JOIN meter_summary mt
        ON mt.meter_no = i.meter_no
    LEFT JOIN meter_status_summary status
        ON status.mtrno = i.meter_no
),
table_details AS
(
    SELECT
        rm.meter_no,
        'meterimage'::text AS table_name,
        COUNT(x.mtrno)::bigint AS record_count,
        string_agg(DISTINCT
            'Event: ' || COALESCE(x.event, ''),
            ', ') AS details
    FROM related_meters rm
    LEFT JOIN public.meterimage x
        ON x.mtrno = rm.related_meter_no
    GROUP BY rm.meter_no

    UNION ALL

    SELECT
        rm.meter_no,
        'metersealdetails',
        COUNT(x.mtrno)::bigint,
        string_agg(DISTINCT
            'Meter: ' || COALESCE(x.mtrno, ''),
            ', ')
    FROM related_meters rm
    LEFT JOIN public.metersealdetails x
        ON x.mtrno = rm.related_meter_no
    GROUP BY rm.meter_no

    UNION ALL

    SELECT
        rm.meter_no,
        'meterreading',
        COUNT(x.mtrno)::bigint,
        NULL::text
    FROM related_meters rm
    LEFT JOIN public.meterreading x
        ON x.mtrno = rm.related_meter_no
    GROUP BY rm.meter_no

    UNION ALL

    SELECT
        om.meter_no,
        'oldmeterdetails (old mtrno)',
        om.old_meter_count,
        om.old_meter_numbers
    FROM old_meter om

    UNION ALL

    SELECT
        om.meter_no,
        'oldmeterdetails',
        om.new_meter_count,
        om.new_meter_details
    FROM old_meter om

    UNION ALL

    SELECT
        ins.meter_no,
        'meterinstallation',
        ins.record_count,
        ins.details
    FROM meter_installation_summary ins

    UNION ALL

    SELECT
        i.meter_no,
        'initialmaster',
        COUNT(x.newmeterserialno)::bigint,
        NULL::text
    FROM input i
    LEFT JOIN public.initialmaster x
        ON x.newmeterserialno = i.meter_no
    GROUP BY i.meter_no

    UNION ALL

    SELECT
        i.meter_no,
        'initialmastersync',
        COUNT(x.metersrno)::bigint,
        string_agg(DISTINCT
            'Account ID: ' || COALESCE(x.accountid::text, ''),
            ', ')
    FROM input i
    LEFT JOIN public.initialmastersync x
        ON x.metersrno = i.meter_no
    GROUP BY i.meter_no

    UNION ALL

    SELECT
        i.meter_no,
        'meterstatus',
        COALESCE(status.record_count, 0)::bigint,
        CASE
            WHEN status.record_count IS NULL THEN NULL
            ELSE 'Latest status: ' ||
                COALESCE(status.latest_meter_status, 'NOT AVAILABLE')
        END
    FROM input i
    LEFT JOIN meter_status_summary status
        ON status.mtrno = i.meter_no

    UNION ALL

    SELECT
        mt.meter_no,
        'meter',
        mt.record_count,
        mt.details
    FROM meter_summary mt

    UNION ALL

    SELECT
        i.meter_no,
        'allocatedmeters',
        COUNT(x.mtrno)::bigint,
        string_agg(DISTINCT
            'Work Type: ' || COALESCE(x.wrktype, ''),
            ', ')
    FROM input i
    LEFT JOIN public.allocatedmeters x
        ON x.mtrno = i.meter_no
    GROUP BY i.meter_no
)
SELECT
    mi.meter_no,
    mi.old_meter_no,
    mi.consumer_no,
    mi.current_status,
    mi.is_sm_to_sm,
    mi.has_meter_installation,
    mi.has_old_meter_details,
    mi.latest_meter_status,
    td.table_name,
    td.record_count,
    CASE
        WHEN td.record_count = 0 THEN 'Not found'
        ELSE td.details
    END AS details
FROM meter_info mi
JOIN table_details td
    ON td.meter_no = mi.meter_no
ORDER BY mi.meter_no, td.table_name;";

    private sealed class InventorySearchRow
    {
        public string Meter_No { get; set; } = "";
        public string? Old_Meter_No { get; set; }
        public string? Consumer_No { get; set; }
        public string? Current_Status { get; set; }
        public bool Is_Sm_To_Sm { get; set; }
        public bool Has_Meter_Installation { get; set; }
        public bool Has_Old_Meter_Details { get; set; }
        public string? Latest_Meter_Status { get; set; }
        public string Table_Name { get; set; } = "";
        public long Record_Count { get; set; }
        public string? Details { get; set; }
    }

    public async Task<IReadOnlyList<MeterInventoryDetailDto>>
        SearchAsync(
            string[] meterNumbers,
            CancellationToken cancellationToken)
    {
        await using var conn =
            (NpgsqlConnection)CreateConnection();

        await conn.OpenAsync(cancellationToken);

        var rows = (await conn.QueryAsync<InventorySearchRow>(
            new CommandDefinition(
                SearchSql,
                new { MeterNumbers = meterNumbers },
                commandTimeout: 120,
                cancellationToken: cancellationToken)))
            .AsList();

        return rows
            .GroupBy(x => x.Meter_No)
            .Select(g =>
            {
                var first = g.First();

                var canMove =
                    !first.Is_Sm_To_Sm &&
                    !string.IsNullOrWhiteSpace(first.Current_Status) &&
                    (first.Has_Meter_Installation ||
                     !first.Has_Old_Meter_Details);

                return new MeterInventoryDetailDto
                {
                    MeterNo = first.Meter_No,
                    OldMeterNo = first.Old_Meter_No,
                    ConsumerNo = first.Consumer_No,
                    CurrentStatus = first.Current_Status,
                    IsSmToSm = first.Is_Sm_To_Sm,
                    CanMoveToInventory = canMove,
                    RestrictionReason = first.Is_Sm_To_Sm
                        ? "SM-to-SM meter is excluded."
                        : !first.Has_Meter_Installation &&
                          first.Has_Old_Meter_Details
                            ? $"Already details found in oldmeterdetails table (newmtrno = {first.Meter_No}); meterinstallation record not found; latest meterstatus = {first.Latest_Meter_Status ?? "NOT AVAILABLE"}."
                            : first.Current_Status == null
                                ? "Meter master record not found."
                                : null,
                    Tables = g.Select(x =>
                        new InventoryTableDetailDto
                        {
                            TableName = x.Table_Name,
                            RecordCount = x.Record_Count,
                            Details = x.Details
                        }).ToList()
                };
            })
            .ToList();
    }

    public byte[] ExportInspectionExcel(
        IReadOnlyCollection<MeterInventoryExcelRow> rows,
        bool eligible)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(
            eligible ? "Eligible Meters" : "Not Eligible Meters");
        var headers = new[]
        {
            "Meter No",
            "Old Meter No",
            "Consumer No",
            "Current Status",
            "SM-to-SM",
            "Eligibility",
            "Restriction Reason"
        };

        for (var column = 0; column < headers.Length; column++)
        {
            worksheet.Cell(1, column + 1).Value = headers[column];
        }

        var rowNumber = 2;
        foreach (var row in rows)
        {
            worksheet.Cell(rowNumber, 1).Value = SafeSpreadsheetText(row.MeterNo);
            worksheet.Cell(rowNumber, 2).Value = SafeSpreadsheetText(row.OldMeterNo);
            worksheet.Cell(rowNumber, 3).Value = SafeSpreadsheetText(row.ConsumerNo);
            worksheet.Cell(rowNumber, 4).Value = SafeSpreadsheetText(row.CurrentStatus);
            worksheet.Cell(rowNumber, 5).Value = row.IsSmToSm ? "Yes" : "No";
            worksheet.Cell(rowNumber, 6).Value =
                eligible ? "Eligible" : "Not eligible";
            worksheet.Cell(rowNumber, 7).Value =
                SafeSpreadsheetText(row.RestrictionReason);
            rowNumber++;
        }

        worksheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        worksheet.SheetView.FreezeRows(1);
        worksheet.Columns().AdjustToContents();
        worksheet.Column(7).Width = 60;
        worksheet.Column(7).Style.Alignment.WrapText = true;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string SafeSpreadsheetText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var firstNonWhitespace = value.FirstOrDefault(
            character => !char.IsWhiteSpace(character));

        return firstNonWhitespace is '=' or '+' or '-' or '@'
            ? $"'{value}"
            : value;
    }

    public async Task<MeterInventoryResultDto>
        ChangeToInventoryAsync(
            string[] meterNumbers,
            string requestedBy,
            CancellationToken cancellationToken)
    {
        var requestId = Guid.NewGuid();

        await using var conn =
            (NpgsqlConnection)CreateConnection();

        await conn.OpenAsync(cancellationToken);

        try
        {
            await using var tx =
                await conn.BeginTransactionAsync(cancellationToken);

            await conn.ExecuteAsync(
                new CommandDefinition(
                    @"CALL assetpulse.sp_change_meters_to_inventory(
                        @MeterNumbers,
                        @RequestedBy,
                        @RequestId
                    );",
                    new
                    {
                        MeterNumbers = meterNumbers,
                        RequestedBy = requestedBy,
                        RequestId = requestId
                    },
                    tx,
                    cancellationToken: cancellationToken));

            var audit = (await conn.QueryAsync<InventoryAuditRow>(
                new CommandDefinition(
                    @"SELECT meter_no, status
                      FROM assetpulse.meter_inventory_audit
                      WHERE request_id = @RequestId;",
                    new { RequestId = requestId },
                    tx,
                    cancellationToken: cancellationToken)))
                .AsList();

            await tx.CommitAsync(cancellationToken);

            return new MeterInventoryResultDto
            {
                RequestId = requestId,
                TotalRequested = meterNumbers.Length,
                TotalProcessed = audit.Count(x => x.Status == "SUCCESS"),
                TotalSkipped = audit.Count(x => x.Status == "SKIPPED"),
                TotalFailed = audit.Count(x => x.Status == "FAILED"),
                ProcessedMeters = audit
                    .Where(x => x.Status == "SUCCESS")
                    .Select(x => x.Meter_No)
                    .ToArray(),
                SkippedMeters = audit
                    .Where(x => x.Status == "SKIPPED")
                    .Select(x => x.Meter_No)
                    .ToArray()
            };
        }
        catch (Exception ex)
        {
            // The business transaction has rolled back.
            // Persist failure records separately.
            const string failureSql = @"
                INSERT INTO assetpulse.meter_inventory_audit
                (
                    request_id,
                    meter_no,
                    action_type,
                    status,
                    requested_by,
                    error_message
                )
                VALUES
                (
                    @RequestId,
                    @MeterNo,
                    'CHANGE_TO_INVENTORY',
                    'FAILED',
                    @RequestedBy,
                    @ErrorMessage
                );";

            try
            {
                foreach (var meter in meterNumbers)
                {
                    await conn.ExecuteAsync(
                        failureSql,
                        new
                        {
                            RequestId = requestId,
                            MeterNo = meter,
                            RequestedBy = requestedBy,
                            ErrorMessage = ex.Message
                        });
                }
            }
            catch(Exception)
            {
                // Do not hide the original business exception.
            }

            throw;
        }
    }

    private sealed class InventoryAuditRow
    {
        public string Meter_No { get; set; } = "";
        public string Status { get; set; } = "";
    }
}
