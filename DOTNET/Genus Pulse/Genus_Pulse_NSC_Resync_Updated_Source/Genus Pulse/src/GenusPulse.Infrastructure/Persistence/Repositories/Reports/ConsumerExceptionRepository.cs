using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.Reports;
using Dapper;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence.Repositories.Reports;

public sealed class ConsumerExceptionRepository(DatabaseConnectionFactory connectionFactory)
    : IConsumerExceptionRepository
{
    private const int ReportQueryTimeoutSeconds = 120;

    private static readonly string[] SupportedInstallTypes =
        ["WC Meter", "LTCT Meter", "HTCT Meter"];

    public async Task<ConsumerExceptionReportDto> GetReportAsync(CancellationToken cancellationToken)
    {
        await using var assetConnection = connectionFactory.Create("Default");
        await using var consumerConnection = connectionFactory.Create("Consumer");
        await assetConnection.OpenAsync(cancellationToken);
        await consumerConnection.OpenAsync(cancellationToken);

        var masterConsumerNumbersTask = assetConnection.QueryAsync<string>(
            new CommandDefinition(
                @"
                SELECT DISTINCT LOWER(BTRIM(consumno::text))
                FROM public.meterinstallation
                WHERE instltype::text = ANY(@InstallTypes)
                  AND consumno IS NOT NULL
                  AND BTRIM(consumno::text) <> '';",
                new { InstallTypes = SupportedInstallTypes },
                commandTimeout: ReportQueryTimeoutSeconds,
                cancellationToken: cancellationToken));

        var portalConsumersTask = consumerConnection.QueryAsync<PortalConsumerRow>(
            new CommandDefinition(
                @"
                SELECT LOWER(BTRIM(kno::text)) AS ConsumerNumber,
                       BOOL_OR(mobile IS NULL OR BTRIM(mobile::text) = '') AS IsMissingMobile
                FROM public.consumer
                WHERE kno IS NOT NULL
                  AND BTRIM(kno::text) <> ''
                GROUP BY LOWER(BTRIM(kno::text));",
                commandTimeout: ReportQueryTimeoutSeconds,
                cancellationToken: cancellationToken));

        await Task.WhenAll(masterConsumerNumbersTask, portalConsumersTask);

        var masterConsumerNumbers = (await masterConsumerNumbersTask)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var consumerMasterCount = masterConsumerNumbers.LongCount();

        var portalConsumers = (await portalConsumersTask).AsList();
        var consumerNumbers = portalConsumers
            .Select(row => row.ConsumerNumber)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var portalMissingMobileNumbers = portalConsumers
            .Where(row => row.IsMissingMobile)
            .Select(row => row.ConsumerNumber)
            .ToArray();

        var missingMobileRows = portalMissingMobileNumbers.Length == 0
            ? []
            : (await assetConnection.QueryAsync<MasterMobileRow>(
                new CommandDefinition(
                    @"
                    SELECT DISTINCT ON (LOWER(BTRIM(mi.consumno::text)))
                        NULLIF(BTRIM(mi.consumno::text), '') AS ConsumerNumber,
                        NULLIF(BTRIM(mi.consumername), '') AS ConsumerName,
                        NULLIF(BTRIM(mi.extension::jsonb ->> 'mobile'), '') AS MobileNumber,
                        mi.mtrno::text AS MeterNo,
                        mi.instltype::text AS InstallType
                    FROM public.meterinstallation mi
                    WHERE mi.instltype::text = ANY(@InstallTypes)
                      AND LOWER(BTRIM(mi.consumno::text)) = ANY(@ConsumerNumbers)
                      AND NULLIF(BTRIM(mi.extension::jsonb ->> 'mobile'), '') IS NOT NULL
                      AND mi.consumno IS NOT NULL
                      AND BTRIM(mi.consumno::text) <> ''
                    ORDER BY LOWER(BTRIM(mi.consumno::text)), mi.mtrno::text NULLS FIRST;",
                    new
                    {
                        InstallTypes = SupportedInstallTypes,
                        ConsumerNumbers = portalMissingMobileNumbers
                    },
                    commandTimeout: ReportQueryTimeoutSeconds,
                    cancellationToken: cancellationToken))).AsList();

        var consumerPortalCount = consumerNumbers.LongCount(
            number => masterConsumerNumbers.Contains(number));

        var missingNumbers = masterConsumerNumbers
            .Where(number => !consumerNumbers.Contains(number))
            .ToArray();
        var missingRows = missingNumbers.Length == 0
            ? []
            : (await assetConnection.QueryAsync<MasterConsumerRow>(
                new CommandDefinition(
                    @"
                    SELECT DISTINCT ON (LOWER(BTRIM(consumno::text)))
                        NULLIF(BTRIM(consumno::text), '') AS ConsumerNumber,
                        NULLIF(BTRIM(consumername), '') AS ConsumerName,
                        mtrno::text AS MeterNo,
                        instltype::text AS InstallType,
                        extension
                    FROM public.meterinstallation
                    WHERE instltype::text = ANY(@InstallTypes)
                      AND LOWER(BTRIM(consumno::text)) = ANY(@ConsumerNumbers)
                      AND consumno IS NOT NULL
                      AND BTRIM(consumno::text) <> ''
                    ORDER BY LOWER(BTRIM(consumno::text)), mtrno::text NULLS FIRST;",
                    new
                    {
                        InstallTypes = SupportedInstallTypes,
                        ConsumerNumbers = missingNumbers
                    },
                    commandTimeout: ReportQueryTimeoutSeconds,
                    cancellationToken: cancellationToken))).AsList();

        var missing = missingRows
            .Select(row => new ConsumerExceptionMissingDto(
                row.ConsumerNumber.Trim(),
                row.ConsumerName,
                GetMobileNumber(row.Extension),
                row.MeterNo,
                row.InstallType))
            .OrderBy(row => row.ConsumerNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var missingMobiles = missingMobileRows
            .Where(row => !string.IsNullOrWhiteSpace(CleanMobileNumber(row.MobileNumber)))
            .Select(row => new ConsumerExceptionMissingMobileDto(
                row.ConsumerNumber.Trim(),
                row.ConsumerName,
                CleanMobileNumber(row.MobileNumber)!,
                row.MeterNo,
                row.InstallType))
            .OrderBy(row => row.ConsumerNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new ConsumerExceptionReportDto(
            consumerPortalCount,
            consumerMasterCount,
            missing.Count,
            missing,
            missingMobiles);
    }

    public async Task<byte[]> ExportMissingConsumersExcelAsync(
        CancellationToken cancellationToken)
    {
        var report = await GetReportAsync(cancellationToken);
        using var workbook = new XLWorkbook();

        var summary = workbook.Worksheets.Add("Summary");
        summary.Cell(1, 1).Value = "Consumer Exception Report";
        summary.Cell(2, 1).Value = "Consumer Portal";
        summary.Cell(2, 2).Value = report.ConsumerPortalCount;
        summary.Cell(3, 1).Value = "Consumer Master";
        summary.Cell(3, 2).Value = report.ConsumerMasterCount;
        summary.Cell(4, 1).Value = "Mismatch / Missing";
        summary.Cell(4, 2).Value = report.DifferenceCount;
        summary.Cell(5, 1).Value = "Missing Portal Mobile";
        summary.Cell(5, 2).Value = report.MissingMobileConsumers.Count;
        summary.Range(1, 1, 1, 2).Merge();
        summary.Range(1, 1, 1, 2).Style.Font.Bold = true;
        summary.Range(2, 1, 5, 1).Style.Font.Bold = true;
        summary.Column(1).Width = 26;
        summary.Column(2).Width = 18;

        var worksheet = workbook.Worksheets.Add("Missing Consumers");
        var headers = new[]
        {
            "Consumer Number",
            "Consumer Name",
            "Meter Number",
            "Install Type",
            "Mobile"
        };

        for (var column = 0; column < headers.Length; column++)
            worksheet.Cell(1, column + 1).Value = headers[column];

        var headerRange = worksheet.Range(1, 1, 1, headers.Length);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");

        var rowNumber = 2;
        foreach (var item in report.MissingConsumers)
        {
            worksheet.Cell(rowNumber, 1).Value = item.ConsumerNumber;
            worksheet.Cell(rowNumber, 2).Value = item.ConsumerName ?? string.Empty;
            worksheet.Cell(rowNumber, 3).Value = item.MeterNo ?? string.Empty;
            worksheet.Cell(rowNumber, 4).Value = item.InstallType ?? string.Empty;
            worksheet.Cell(rowNumber, 5).Value = item.MobileNumber ?? string.Empty;
            rowNumber++;
        }

        worksheet.SheetView.FreezeRows(1);
        worksheet.RangeUsed()?.SetAutoFilter();
        worksheet.Column(1).Width = 22;
        worksheet.Column(2).Width = 32;
        worksheet.Column(3).Width = 22;
        worksheet.Column(4).Width = 20;
        worksheet.Column(5).Width = 18;

        var mobileWorksheet = workbook.Worksheets.Add("Missing Portal Mobile");
        for (var column = 0; column < headers.Length; column++)
            mobileWorksheet.Cell(1, column + 1).Value = headers[column];

        var mobileHeaderRange = mobileWorksheet.Range(1, 1, 1, headers.Length);
        mobileHeaderRange.Style.Font.Bold = true;
        mobileHeaderRange.Style.Font.FontColor = XLColor.White;
        mobileHeaderRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");

        rowNumber = 2;
        foreach (var item in report.MissingMobileConsumers)
        {
            mobileWorksheet.Cell(rowNumber, 1).Value = item.ConsumerNumber;
            mobileWorksheet.Cell(rowNumber, 2).Value = item.ConsumerName ?? string.Empty;
            mobileWorksheet.Cell(rowNumber, 3).Value = item.MeterNo ?? string.Empty;
            mobileWorksheet.Cell(rowNumber, 4).Value = item.InstallType ?? string.Empty;
            mobileWorksheet.Cell(rowNumber, 5).Value = item.MobileNumber;
            rowNumber++;
        }

        mobileWorksheet.SheetView.FreezeRows(1);
        mobileWorksheet.RangeUsed()?.SetAutoFilter();
        mobileWorksheet.Column(1).Width = 22;
        mobileWorksheet.Column(2).Width = 32;
        mobileWorksheet.Column(3).Width = 22;
        mobileWorksheet.Column(4).Width = 20;
        mobileWorksheet.Column(5).Width = 18;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<byte[]> ExportMissingConsumersCsvAsync(
        CancellationToken cancellationToken)
    {
        var report = await GetReportAsync(cancellationToken);
        var csv = new StringBuilder();
        AppendCsvRow(
            csv,
            "Report",
            "Consumer Number",
            "Consumer Name",
            "Meter Number",
            "Install Type",
            "Mobile");

        foreach (var item in report.MissingConsumers)
        {
            AppendCsvRow(
                csv,
                "Missing Consumer",
                item.ConsumerNumber,
                item.ConsumerName,
                item.MeterNo,
                item.InstallType,
                item.MobileNumber);
        }

        foreach (var item in report.MissingMobileConsumers)
        {
            AppendCsvRow(
                csv,
                "Missing Portal Mobile",
                item.ConsumerNumber,
                item.ConsumerName,
                item.MeterNo,
                item.InstallType,
                item.MobileNumber);
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)
            .GetBytes(csv.ToString());
    }

    public async Task<ConsumerSyncResultDto> SyncMissingAsync(
        IReadOnlyCollection<string>? consumerNumbers,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var uniqueNumbers = (consumerNumbers ?? [])
            .Where(number => !string.IsNullOrWhiteSpace(number))
            .Select(number => number.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (uniqueNumbers.Count == 0)
        {
            return new ConsumerSyncResultDto(0, 0, 0, 0, []);
        }

        await using var assetConnection = connectionFactory.Create("Default");
        await assetConnection.OpenAsync(cancellationToken);

        var masterRows = (await assetConnection.QueryAsync<MasterConsumerRow>(
            new CommandDefinition(
                @"
                SELECT DISTINCT ON (LOWER(BTRIM(consumno::text)))
                    NULLIF(BTRIM(consumno::text), '') AS ConsumerNumber,
                    NULLIF(BTRIM(consumername), '') AS ConsumerName,
                    mtrno::text AS MeterNo,
                    instltype::text AS InstallType,
                    extension
                FROM public.meterinstallation
                WHERE instltype::text = ANY(@InstallTypes)
                  AND LOWER(BTRIM(consumno::text)) = ANY(@ConsumerNumbers)
                  AND consumno IS NOT NULL
                  AND BTRIM(consumno::text) <> ''
                ORDER BY LOWER(BTRIM(consumno::text)), mtrno::text NULLS FIRST;",
                new
                {
                    InstallTypes = SupportedInstallTypes,
                    ConsumerNumbers = uniqueNumbers
                        .Select(number => number.ToLowerInvariant())
                        .ToArray()
                },
                cancellationToken: cancellationToken))).AsList();

        var detailsByConsumer = masterRows
            .Where(row => !string.IsNullOrWhiteSpace(row.ConsumerNumber))
            .GroupBy(row => row.ConsumerNumber.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        var sourceKeys = detailsByConsumer.Values
            .Where(row => !string.IsNullOrWhiteSpace(row.MeterNo))
            .ToList();
        var sourceDetailsByConsumer = new Dictionary<string, ConsumerSourceDetails>(
            StringComparer.OrdinalIgnoreCase);

        if (sourceKeys.Count > 0)
        {
            var sourceDetails = (await assetConnection.QueryAsync<ConsumerSourceDetails>(
                new CommandDefinition(
                    @"
                    WITH requested_pairs AS
                    (
                        SELECT DISTINCT
                            LOWER(BTRIM(consumer_number)) AS consumer_number,
                            LOWER(BTRIM(meter_number)) AS meter_number
                        FROM UNNEST(@ConsumerNumbers::text[], @MeterNumbers::text[])
                            AS requested(consumer_number, meter_number)
                    )
                    SELECT DISTINCT ON (candidate.""ConsumerNumber"", candidate.""MeterNo"")
                        candidate.""ConsumerNumber"",
                        candidate.""MeterNo"",
                        candidate.""ConsumerName"",
                        candidate.""Email"",
                        candidate.""MobileNumber"",
                        candidate.""Address"",
                        candidate.""PinCode""
                    FROM
                    (
                        SELECT
                            NULLIF(LOWER(BTRIM(rj.kno::text)), '') AS ""ConsumerNumber"",
                            NULLIF(LOWER(BTRIM(rj.meterno::text)), '') AS ""MeterNo"",
                            NULLIF(BTRIM(rj.name), '') AS ""ConsumerName"",
                            NULLIF(BTRIM(rj.emailid), '') AS ""Email"",
                            NULLIF(BTRIM(rj.mobileno::text), '') AS ""MobileNumber"",
                            NULLIF(BTRIM(rj.address), '') AS ""Address"",
                            NULL::text AS ""PinCode"",
                            2 AS source_priority
                        FROM public.initialmastersyncRJ rj
                        INNER JOIN requested_pairs requested
                            ON LOWER(BTRIM(rj.kno::text)) = requested.consumer_number
                           AND LOWER(BTRIM(rj.meterno::text)) = requested.meter_number

                        UNION ALL

                        SELECT
                            NULLIF(LOWER(BTRIM(uppcl.accountid::text)), '') AS ""ConsumerNumber"",
                            NULLIF(LOWER(BTRIM(uppcl.metersrno::text)), '') AS ""MeterNo"",
                            NULLIF(BTRIM(uppcl.consumername), '') AS ""ConsumerName"",
                            NULLIF(BTRIM(uppcl.email), '') AS ""Email"",
                            NULLIF(BTRIM(uppcl.mobilenumber::text), '') AS ""MobileNumber"",
                            NULLIF(BTRIM(CONCAT_WS(' ',
                                NULLIF(BTRIM(uppcl.address1), ''),
                                NULLIF(BTRIM(uppcl.address2), ''),
                                NULLIF(BTRIM(uppcl.address3), ''))), '') AS ""Address"",
                            NULLIF(BTRIM(uppcl.postcode::text), '') AS ""PinCode"",
                            1 AS source_priority
                        FROM public.initialmastersync uppcl
                        INNER JOIN requested_pairs requested
                            ON LOWER(BTRIM(uppcl.accountid::text)) = requested.consumer_number
                           AND LOWER(BTRIM(uppcl.metersrno::text)) = requested.meter_number

                        UNION ALL

                        SELECT
                            NULLIF(LOWER(BTRIM(mi.consumno::text)), '') AS ""ConsumerNumber"",
                            NULLIF(LOWER(BTRIM(mi.mtrno::text)), '') AS ""MeterNo"",
                            NULLIF(BTRIM(mi.consumername), '') AS ""ConsumerName"",
                            NULL::text AS ""Email"",
                            mi.extension::jsonb ->> 'mobile'::text AS ""MobileNumber"",
                            NULLIF(BTRIM(mi.instladds), '') AS ""Address"",
                            NULL::text AS ""PinCode"",
                            3 AS source_priority
                        FROM public.meterinstallation mi
                        INNER JOIN requested_pairs requested
                            ON LOWER(BTRIM(mi.consumno::text)) = requested.consumer_number
                           AND LOWER(BTRIM(mi.mtrno::text)) = requested.meter_number
                    ) candidate
                    ORDER BY
                        candidate.""ConsumerNumber"",
                        candidate.""MeterNo"",
                        candidate.source_priority;",
                    new
                    {
                        ConsumerNumbers = sourceKeys
                            .Select(row => row.ConsumerNumber.Trim().ToLowerInvariant())
                            .ToArray(),
                        MeterNumbers = sourceKeys
                            .Select(row => row.MeterNo!.Trim().ToLowerInvariant())
                            .ToArray()
                    },
                    cancellationToken: cancellationToken))).AsList();

            sourceDetailsByConsumer = sourceDetails
                .GroupBy(row => row.ConsumerNumber.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.First(),
                    StringComparer.OrdinalIgnoreCase);
        }

        await using var consumerConnection = connectionFactory.Create("Consumer");
        await consumerConnection.OpenAsync(cancellationToken);

        var consumerColumns = (await consumerConnection.QueryAsync<string>(
            new CommandDefinition(
                @"
                SELECT column_name
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND table_name = 'consumer';",
                cancellationToken: cancellationToken)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var normalizedConsumerNumbers = uniqueNumbers
            .Select(number => number.ToLowerInvariant())
            .ToArray();
        var existingConsumerNumbers = (await consumerConnection.QueryAsync<string>(
            new CommandDefinition(
                @"
                SELECT DISTINCT LOWER(BTRIM(kno::text))
                FROM public.consumer
                WHERE LOWER(BTRIM(kno::text)) = ANY(@ConsumerNumbers);",
                new { ConsumerNumbers = normalizedConsumerNumbers },
                cancellationToken: cancellationToken)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var normalizedEmails = sourceDetailsByConsumer.Values
            .Select(detail => detail.Email)
            .Where(email => !string.IsNullOrWhiteSpace(email))
            .Select(email => email!.Trim().ToLowerInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var existingEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (consumerColumns.Contains("email") && normalizedEmails.Length > 0)
        {
            existingEmails = (await consumerConnection.QueryAsync<string>(
                new CommandDefinition(
                    @"
                    SELECT DISTINCT LOWER(BTRIM(email::text))
                    FROM public.consumer
                    WHERE email IS NOT NULL
                      AND LOWER(BTRIM(email::text)) = ANY(@Emails);",
                    new { Emails = normalizedEmails },
                    cancellationToken: cancellationToken)))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        var failures = new List<ConsumerSyncFailureDto>();
        var claimedEmailAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var added = 0;
        var alreadyPresent = 0;

        foreach (var consumerNumber in uniqueNumbers)
        {
            if (!detailsByConsumer.TryGetValue(consumerNumber, out var detail))
            {
                const string reason = "Consumer is not present in the meter installation master.";
                failures.Add(new ConsumerSyncFailureDto(consumerNumber, reason));
                await RecordSyncAuditAsync(
                    assetConnection,
                    consumerNumber,
                    actorUserId,
                    "FAILED",
                    reason,
                    cancellationToken);
                continue;
            }

            if (existingConsumerNumbers.Contains(consumerNumber))
            {
                alreadyPresent++;
                await RecordSyncAuditAsync(
                    assetConnection,
                    consumerNumber,
                    actorUserId,
                    "ALREADY_PRESENT",
                    null,
                    cancellationToken);
                continue;
            }

            string? auditReason = null;
            string? claimedEmail = null;
            try
            {
                await using var transaction =
                    await consumerConnection.BeginTransactionAsync(cancellationToken);

                sourceDetailsByConsumer.TryGetValue(consumerNumber, out var sourceDetail);
                var email = sourceDetail?.Email;
                if (!string.IsNullOrWhiteSpace(email) && consumerColumns.Contains("email"))
                {
                    var normalizedEmail = email.Trim().ToLowerInvariant();
                    if (existingEmails.Contains(normalizedEmail) ||
                        claimedEmailAddresses.Contains(normalizedEmail))
                    {
                        email = null;
                    }
                    else
                    {
                        claimedEmail = normalizedEmail;
                    }
                }

                var insertColumns = new List<string>();
                var parameters = new DynamicParameters();

                void AddColumn(string column, object? value)
                {
                    if (!consumerColumns.Contains(column))
                        return;
                    insertColumns.Add(column);
                    parameters.Add($"@{column}", value);
                }

                var mobileNumber = sourceDetail?.MobileNumber;
                AddColumn("kno", consumerNumber);
                AddColumn("consumername", sourceDetail?.ConsumerName);
                AddColumn("dob", null);
                AddColumn("gender", null);
                AddColumn("email", email);
                AddColumn("mobile", CleanMobileNumber(mobileNumber));
                AddColumn("adds", sourceDetail?.Address);
                AddColumn("city", null);
                AddColumn("district", null);
                AddColumn("state", null);
                AddColumn("pincode", sourceDetail?.PinCode);
                AddColumn("createddate", DateTime.UtcNow);
                AddColumn("createdby", actorUserId);
                AddColumn("mobilenumberkyc", mobileNumber);

                if (!insertColumns.Contains("kno", StringComparer.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "The consumermanagement.public.consumer table does not contain a kno column.");
                }

                var columnNames = string.Join(", ", insertColumns.Select(column => $"\"{column}\""));
                var parameterNames = string.Join(", ",
                    insertColumns.Select(column => $"@{column}"));
                var insertSql = $@"
                    WITH inserted_consumer AS
                    (
                        INSERT INTO public.consumer ({columnNames})
                        VALUES ({parameterNames})
                        RETURNING id, email, mobile, createdby, consumername, gender, source
                    ),
                    inserted_user AS
                    (
                        INSERT INTO public.users
                        (
                            parent_id,
                            consumer_id,
                            email,
                            mobile,
                            created_date,
                            created_by,
                            name,
                            gender,
                            source
                        )
                        SELECT
                            NULL,
                            c.id,
                            c.email,
                            c.mobile,
                            NOW(),
                            c.createdby,
                            c.consumername,
                            c.gender,
                            c.source
                        FROM inserted_consumer c
                        WHERE NOT EXISTS
                        (
                            SELECT 1
                            FROM public.users u
                            WHERE u.consumer_id = c.id
                              AND u.parent_id IS NULL
                        )
                    )
                    SELECT id FROM inserted_consumer;";

                _ = await consumerConnection.QuerySingleAsync<long>(
                    new CommandDefinition(
                        insertSql,
                        parameters,
                        transaction,
                        cancellationToken: cancellationToken));

                await transaction.CommitAsync(cancellationToken);
                added++;
                if (claimedEmail is not null)
                    claimedEmailAddresses.Add(claimedEmail);
            }
            catch (Exception ex)
            {
                auditReason = ex.Message;
                failures.Add(new ConsumerSyncFailureDto(consumerNumber, auditReason));
            }

            await RecordSyncAuditAsync(
                assetConnection,
                consumerNumber,
                actorUserId,
                auditReason is null ? "ADDED" : "FAILED",
                auditReason,
                cancellationToken);
        }

        return new ConsumerSyncResultDto(
            uniqueNumbers.Count,
            added,
            alreadyPresent,
            failures.Count,
            failures);
    }

    public async Task<ConsumerMobileSyncResultDto> SyncMissingMobilesAsync(
        IReadOnlyCollection<string>? consumerNumbers,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var uniqueNumbers = (consumerNumbers ?? [])
            .Where(number => !string.IsNullOrWhiteSpace(number))
            .Select(number => number.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (uniqueNumbers.Count == 0)
            return new ConsumerMobileSyncResultDto(0, 0, 0, 0, []);

        await using var assetConnection = connectionFactory.Create("Default");
        await assetConnection.OpenAsync(cancellationToken);

        var masterMobiles = (await assetConnection.QueryAsync<MasterMobileRow>(
            new CommandDefinition(
                @"
                WITH master_rows AS
                (
                    SELECT
                        LOWER(BTRIM(mi.consumno::text)) AS ""ConsumerKey"",
                        NULLIF(BTRIM(mi.consumno::text), '') AS ""ConsumerNumber"",
                        NULLIF(BTRIM(mi.consumername), '') AS ""ConsumerName"",
                        NULLIF(BTRIM(mi.instladds), '') AS ""Address"",
                        NULLIF(BTRIM(mi.extension::jsonb ->> 'mobile'), '') AS ""MobileNumber"",
                        mi.mtrno::text AS ""MeterNo""
                    FROM public.meterinstallation mi
                    WHERE mi.instltype::text = ANY(@InstallTypes)
                      AND LOWER(BTRIM(mi.consumno::text)) = ANY(@ConsumerNumbers)
                      AND mi.consumno IS NOT NULL
                      AND BTRIM(mi.consumno::text) <> ''
                ),
                eligible AS
                (
                    SELECT DISTINCT ON (""ConsumerKey"") *
                    FROM master_rows
                    WHERE ""MobileNumber"" IS NOT NULL
                    ORDER BY ""ConsumerKey"", ""MeterNo"" NULLS FIRST
                )
                SELECT
                    eligible.""ConsumerNumber"",
                    eligible.""MobileNumber"",
                    COALESCE(
                        eligible.""ConsumerName"",
                        (
                            SELECT candidate.""ConsumerName""
                            FROM master_rows candidate
                            WHERE candidate.""ConsumerKey"" = eligible.""ConsumerKey""
                              AND candidate.""ConsumerName"" IS NOT NULL
                            ORDER BY candidate.""MeterNo"" NULLS FIRST
                            LIMIT 1
                        )) AS ""ConsumerName"",
                    COALESCE(
                        eligible.""Address"",
                        (
                            SELECT candidate.""Address""
                            FROM master_rows candidate
                            WHERE candidate.""ConsumerKey"" = eligible.""ConsumerKey""
                              AND candidate.""Address"" IS NOT NULL
                            ORDER BY candidate.""MeterNo"" NULLS FIRST
                            LIMIT 1
                        )) AS ""Address""
                FROM eligible;",
                new
                {
                    InstallTypes = SupportedInstallTypes,
                    ConsumerNumbers = uniqueNumbers
                        .Select(number => number.ToLowerInvariant())
                        .ToArray()
                },
                cancellationToken: cancellationToken))).AsList();

        var mobileByConsumer = masterMobiles
            .Select(row => new
            {
                row.ConsumerNumber,
                row.ConsumerName,
                row.Address,
                SourceMobileNumber = row.MobileNumber?.Trim(),
                PortalMobileNumber = CleanMobileNumber(row.MobileNumber)
            })
            .Where(row => !string.IsNullOrWhiteSpace(row.PortalMobileNumber))
            .GroupBy(row => row.ConsumerNumber.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => group.First(),
                StringComparer.OrdinalIgnoreCase);

        await using var consumerConnection = connectionFactory.Create("Consumer");
        await consumerConnection.OpenAsync(cancellationToken);

        var consumerColumns = (await consumerConnection.QueryAsync<string>(
            new CommandDefinition(
                @"
                SELECT column_name
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND table_name = 'consumer';",
                cancellationToken: cancellationToken)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (!consumerColumns.Contains("mobile"))
        {
            throw new InvalidOperationException(
                "The consumermanagement.public.consumer table does not contain a mobile column.");
        }

        var consumerAssignments = new List<string> { "\"mobile\" = @Mobile" };
        if (consumerColumns.Contains("mobilenumberkyc"))
            consumerAssignments.Add("\"mobilenumberkyc\" = @MobileKyc");
        if (consumerColumns.Contains("consumername"))
        {
            consumerAssignments.Add(
                "\"consumername\" = CASE WHEN @ConsumerName IS NOT NULL " +
                "AND (\"consumername\" IS NULL OR BTRIM(\"consumername\"::text) = '') " +
                "THEN @ConsumerName ELSE \"consumername\" END");
        }
        if (consumerColumns.Contains("adds"))
        {
            consumerAssignments.Add(
                "\"adds\" = CASE WHEN @Address IS NOT NULL " +
                "AND (\"adds\" IS NULL OR BTRIM(\"adds\"::text) = '') " +
                "THEN @Address ELSE \"adds\" END");
        }

        var updateConsumerSql = $@"
            UPDATE public.consumer
            SET {string.Join(", ", consumerAssignments)}
            WHERE LOWER(BTRIM(kno::text)) = @ConsumerNumber
              AND (mobile IS NULL OR BTRIM(mobile::text) = '')
            RETURNING id;";

        var failures = new List<ConsumerSyncFailureDto>();
        var updatedCount = 0;
        var alreadyPopulatedCount = 0;

        foreach (var consumerNumber in uniqueNumbers)
        {
            if (!mobileByConsumer.TryGetValue(consumerNumber, out var sourceMobile))
            {
                const string reason =
                    "No available mobile number was found in the supported meter installation master.";
                failures.Add(new ConsumerSyncFailureDto(consumerNumber, reason));
                await RecordSyncAuditAsync(
                    assetConnection,
                    consumerNumber,
                    actorUserId,
                    "FAILED",
                    reason,
                    cancellationToken,
                    "CONSUMER_MOBILE_SYNC");
                continue;
            }

            try
            {
                await using var transaction =
                    await consumerConnection.BeginTransactionAsync(cancellationToken);
                var consumerIds = (await consumerConnection.QueryAsync<long>(
                    new CommandDefinition(
                        updateConsumerSql,
                        new
                        {
                            ConsumerNumber = consumerNumber.ToLowerInvariant(),
                            Mobile = sourceMobile.PortalMobileNumber!,
                            MobileKyc = sourceMobile.SourceMobileNumber!,
                            sourceMobile.ConsumerName,
                            sourceMobile.Address
                        },
                        transaction,
                        cancellationToken: cancellationToken))).AsList();

                if (consumerIds.Count == 0)
                {
                    var exists = await consumerConnection.ExecuteScalarAsync<bool>(
                        new CommandDefinition(
                            @"
                            SELECT EXISTS
                            (
                                SELECT 1
                                FROM public.consumer
                                WHERE LOWER(BTRIM(kno::text)) = @ConsumerNumber
                            );",
                            new { ConsumerNumber = consumerNumber.ToLowerInvariant() },
                            transaction,
                            cancellationToken: cancellationToken));

                    await transaction.CommitAsync(cancellationToken);
                    if (!exists)
                    {
                        const string reason =
                            "Consumer is not present in the Consumer Portal.";
                        failures.Add(new ConsumerSyncFailureDto(consumerNumber, reason));
                        await RecordSyncAuditAsync(
                            assetConnection,
                            consumerNumber,
                            actorUserId,
                            "FAILED",
                            reason,
                            cancellationToken,
                            "CONSUMER_MOBILE_SYNC");
                    }
                    else
                    {
                        alreadyPopulatedCount++;
                        await RecordSyncAuditAsync(
                            assetConnection,
                            consumerNumber,
                            actorUserId,
                            "ALREADY_PRESENT",
                            null,
                            cancellationToken,
                            "CONSUMER_MOBILE_SYNC");
                    }
                    continue;
                }

                await consumerConnection.ExecuteAsync(
                    new CommandDefinition(
                        @"
                        UPDATE public.users
                        SET mobile = @Mobile,
                            name = CASE WHEN @ConsumerName IS NOT NULL
                                AND (name IS NULL OR BTRIM(name::text) = '')
                                THEN @ConsumerName ELSE name END
                        WHERE parent_id IS NULL
                          AND consumer_id = ANY(@ConsumerIds);",
                        new
                        {
                            Mobile = sourceMobile.PortalMobileNumber!,
                            sourceMobile.ConsumerName,
                            ConsumerIds = consumerIds.ToArray()
                        },
                        transaction,
                        cancellationToken: cancellationToken));

                await consumerConnection.ExecuteAsync(
                    new CommandDefinition(
                        @"
                        INSERT INTO public.users
                        (
                            parent_id,
                            consumer_id,
                            email,
                            mobile,
                            created_date,
                            created_by,
                            name,
                            gender,
                            source
                        )
                        SELECT
                            NULL,
                            c.id,
                            c.email,
                            c.mobile,
                            NOW(),
                            c.createdby,
                            c.consumername,
                            c.gender,
                            c.source
                        FROM public.consumer c
                        WHERE c.id = ANY(@ConsumerIds)
                          AND NOT EXISTS
                          (
                              SELECT 1
                              FROM public.users u
                              WHERE u.consumer_id = c.id
                                AND u.parent_id IS NULL
                          );",
                        new { ConsumerIds = consumerIds.ToArray() },
                        transaction,
                        cancellationToken: cancellationToken));

                await transaction.CommitAsync(cancellationToken);
                updatedCount++;
                await RecordSyncAuditAsync(
                    assetConnection,
                    consumerNumber,
                    actorUserId,
                    "UPDATED",
                    null,
                    cancellationToken,
                    "CONSUMER_MOBILE_SYNC");
            }
            catch (Exception exception) when (
                exception is NpgsqlException or InvalidOperationException)
            {
                failures.Add(new ConsumerSyncFailureDto(consumerNumber, exception.Message));
                await RecordSyncAuditAsync(
                    assetConnection,
                    consumerNumber,
                    actorUserId,
                    "FAILED",
                    exception.Message,
                    cancellationToken,
                    "CONSUMER_MOBILE_SYNC");
            }
        }

        return new ConsumerMobileSyncResultDto(
            uniqueNumbers.Count,
            updatedCount,
            alreadyPopulatedCount,
            failures.Count,
            failures);
    }

    private static void AppendCsvRow(StringBuilder csv, params string?[] values)
    {
        var escapedValues = values.Select(value =>
        {
            var text = value ?? string.Empty;
            var trimmed = text.TrimStart();
            if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0]))
                text = $"'{text}";

            return $"\"{text.Replace("\"", "\"\"")}\"";
        });

        csv.AppendLine(string.Join(",", escapedValues));
    }

    private static async Task RecordSyncAuditAsync(
        NpgsqlConnection assetConnection,
        string consumerNumber,
        long actorUserId,
        string result,
        string? reason,
        CancellationToken cancellationToken,
        string actionType = "CONSUMER_SYNC")
    {
        await assetConnection.ExecuteAsync(
            new CommandDefinition(
                @"
                INSERT INTO assetpulse.audit_missing_data_CP
                    (consumer_number, action_type, requested_by, result, reason)
                VALUES
                    (@ConsumerNumber, @ActionType, @RequestedBy, @Result, @Reason);",
                new
                {
                    ConsumerNumber = consumerNumber,
                    ActionType = actionType,
                    RequestedBy = actorUserId,
                    Result = result,
                    Reason = reason
                },
                cancellationToken: cancellationToken));
    }

    private static string? GetMobileNumber(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        try
        {
            using var document = JsonDocument.Parse(extension);
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (string.Equals(property.Name, "mobileNumberKyc",
                        StringComparison.OrdinalIgnoreCase))
                {
                    return property.Value.ValueKind == JsonValueKind.String
                        ? property.Value.GetString()
                        : property.Value.ToString();
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    private static string? CleanMobileNumber(string? mobileNumber) =>
        string.IsNullOrWhiteSpace(mobileNumber)
            ? null
            : mobileNumber.Replace("+91", "", StringComparison.OrdinalIgnoreCase).Trim();

    private sealed class MasterConsumerRow
    {
        public string ConsumerNumber { get; set; } = string.Empty;
        public string? ConsumerName { get; set; }
        public string? MeterNo { get; set; }
        public string? InstallType { get; set; }
        public string? Extension { get; set; }
    }

    private sealed class PortalConsumerRow
    {
        public string ConsumerNumber { get; set; } = string.Empty;
        public bool IsMissingMobile { get; set; }
    }

    private sealed class MasterMobileRow
    {
        public string ConsumerNumber { get; set; } = string.Empty;
        public string? ConsumerName { get; set; }
        public string? Address { get; set; }
        public string? MobileNumber { get; set; }
        public string? MeterNo { get; set; }
        public string? InstallType { get; set; }
    }

    private sealed class ConsumerSourceDetails
    {
        public string ConsumerNumber { get; set; } = string.Empty;
        public string MeterNo { get; set; } = string.Empty;
        public string? ConsumerName { get; set; }
        public string? Email { get; set; }
        public string? MobileNumber { get; set; }
        public string? Address { get; set; }
        public string? PinCode { get; set; }
    }

}
