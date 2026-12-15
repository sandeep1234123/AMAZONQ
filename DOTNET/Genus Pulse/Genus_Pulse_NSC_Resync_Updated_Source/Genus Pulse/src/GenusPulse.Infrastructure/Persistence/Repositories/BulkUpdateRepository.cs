using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Dapper;
using ExcelDataReader;
using GenusPulse.Application.Common.Interfaces;
using Microsoft.VisualBasic.FileIO;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

public sealed class BulkUpdateRepository(
    DatabaseConnectionFactory connectionFactory,
    DatabaseProfileContext profileContext) : IBulkUpdateRepository
{
    private const int MaximumUploadRows = 300_000;
    private const int MaximumProfiles = 25;
    private static readonly int[] SupportedBatchSizes = [500, 1000, 2000, 5000, 10000];
    private static readonly Regex IdentifierPattern = new(
        "^[A-Za-z_][A-Za-z0-9_]{0,62}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    static BulkUpdateRepository() =>
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public async Task<IReadOnlyList<BulkUpdateTypeResponse>> GetTypesAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create("Default");
        const string sql = """
            SELECT t.update_type_id AS Id,
                   t.display_name AS Label,
                   t.description AS Description,
                   m.match_type AS MatchTypeId,
                   m.match_label AS MatchLabel
            FROM assetpulse.bulk_update_type t
            LEFT JOIN assetpulse.bulk_update_master m
              ON m.update_type_id = t.update_type_id
             AND m.is_active
            WHERE t.is_active
            ORDER BY t.display_name, m.match_label;
            """;
        var rows = await connection.QueryAsync<TypeRuleRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        return rows
            .GroupBy(row => new { row.Id, row.Label, row.Description })
            .Select(group => new BulkUpdateTypeResponse(
                group.Key.Id,
                group.Key.Label,
                group.Key.Description,
                group
                    .Where(row => row.MatchTypeId is not null)
                    .Select(row => new BulkUpdateMatchTypeResponse(
                        row.MatchTypeId!,
                        row.MatchLabel!))
                    .ToArray()))
            .ToArray();
    }

    public async Task<BulkUpdateBatchResponse> UploadAsync(
        Stream fileStream,
        string fileName,
        string updateTypeId,
        string? matchType,
        IReadOnlyCollection<string> targetProfiles,
        int batchSize,
        long? uploadedByUserId,
        string uploadedBy,
        CancellationToken cancellationToken)
    {
        var normalizedFileName = Path.GetFileName(fileName);
        var extension = Path.GetExtension(normalizedFileName).ToLowerInvariant();
        if (extension is not (".xls" or ".xlsx" or ".csv"))
            throw new ArgumentException("Upload an XLS, XLSX, or CSV file.");
        if (string.IsNullOrWhiteSpace(normalizedFileName) || normalizedFileName.Length > 260)
            throw new ArgumentException("The file name is invalid or too long.");
        if (targetProfiles.Count is < 1 or > MaximumProfiles ||
            targetProfiles.Any(string.IsNullOrWhiteSpace) ||
            targetProfiles.Distinct(StringComparer.OrdinalIgnoreCase).Count() != targetProfiles.Count)
            throw new ArgumentException($"Select between 1 and {MaximumProfiles} unique database profiles.");
        if (!SupportedBatchSizes.Contains(batchSize))
            throw new ArgumentException("Batch size must be 500, 1000, 2000, 5000, or 10000.");

        var rules = await GetRulesAsync(updateTypeId, cancellationToken);
        if (rules.Count == 0)
            throw new ArgumentException("The selected update type has no active field configuration.");

        var selectedRule = string.IsNullOrWhiteSpace(matchType)
            ? null
            : rules.SingleOrDefault(rule =>
                string.Equals(rule.MatchType, matchType, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(matchType) && selectedRule is null)
            throw new ArgumentException("The selected match criteria is not configured for this update type.");

        var batchId = Guid.NewGuid();
        var parsedRows = ParseFile(fileStream, extension, rules, selectedRule);
        if (parsedRows.Count == 0)
            throw new ArgumentException("The file contains no rows with a supported match and new-value column.");
        if (parsedRows.Count > MaximumUploadRows)
            throw new ArgumentException($"An upload may contain at most {MaximumUploadRows:N0} data rows.");

        var duplicateKeys = parsedRows
            .Where(row => !string.IsNullOrWhiteSpace(row.MatchValue))
            .GroupBy(row => $"{row.MatchType}\u001f{row.MatchValue.Trim()}", StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var centralProfileId = profileContext.ProfileId
            ?? throw new InvalidOperationException("No database profile is selected for this request.");
        await using var connection = connectionFactory.CreateForProfile(centralProfileId, "Default");
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        const string insertBatchSql = """
            INSERT INTO assetpulse.bulk_update_batch
            (
                batch_id, file_name, update_type_id, uploaded_by_user_id, uploaded_by,
                target_profiles, status, batch_size, total_records, pending_records
            )
            VALUES
            (
                @BatchId, @FileName, @UpdateTypeId, @UploadedByUserId, @UploadedBy,
                @TargetProfiles, 'Uploaded', @BatchSize, @TotalRecords, @TotalRecords
            );
            """;

        await connection.ExecuteAsync(new CommandDefinition(
            insertBatchSql,
            new
            {
                BatchId = batchId,
                FileName = normalizedFileName,
                UpdateTypeId = updateTypeId,
                UploadedByUserId = uploadedByUserId,
                UploadedBy = Limit(uploadedBy, 200),
                TargetProfiles = targetProfiles.ToArray(),
                BatchSize = batchSize,
                TotalRecords = (long)parsedRows.Count * targetProfiles.Count
            },
            transaction,
            cancellationToken: cancellationToken));

        const string insertRowsSql = """
            INSERT INTO assetpulse.bulk_update_row
            (
                batch_id, profile_id, row_number, match_type, match_value, new_value, remarks,
                source_error, validation_status
            )
            SELECT @BatchId, @ProfileId, s.row_number, s.match_type, s.match_value,
                   s.new_value, s.remarks,
                   s.validation_error,
                   CASE WHEN s.validation_error IS NULL THEN 'Pending' ELSE 'Failed' END
            FROM unnest(
                @RowNumbers::bigint[],
                @MatchTypes::text[],
                @MatchValues::text[],
                @NewValues::text[],
                @Remarks::text[],
                @ValidationErrors::text[]
            ) AS s(row_number, match_type, match_value, new_value, remarks, validation_error);
            """;

        foreach (var profileId in targetProfiles)
        {
            foreach (var chunk in parsedRows.Chunk(1000))
            {
                var rows = chunk.ToArray();
                var numbers = rows.Select(row => row.RowNumber).ToArray();
                var types = rows.Select(row => row.MatchType).ToArray();
                var values = rows.Select(row => row.MatchValue.Trim()).ToArray();
                var newValues = rows.Select(row => row.NewValue.Trim()).ToArray();
                var remarks = rows.Select(row => Limit(row.Remarks, 4000)).ToArray();
                var validationErrors = rows.Select(row =>
                {
                    var rowErrors = new List<string>();
                    if (!string.IsNullOrWhiteSpace(row.SourceError))
                        rowErrors.Add(row.SourceError);
                    if (string.IsNullOrWhiteSpace(row.MatchValue))
                        rowErrors.Add("Match value is blank.");
                    if (string.IsNullOrWhiteSpace(row.NewValue))
                        rowErrors.Add("New value is blank.");
                    var key = $"{row.MatchType}\u001f{row.MatchValue.Trim()}";
                    if (duplicateKeys.Contains(key))
                        rowErrors.Add("Duplicate match value in uploaded file.");
                    return rowErrors.Count == 0 ? null : string.Join(" ", rowErrors);
                }).ToArray();

                await connection.ExecuteAsync(new CommandDefinition(
                    insertRowsSql,
                    new
                    {
                        BatchId = batchId,
                        ProfileId = profileId,
                        RowNumbers = numbers,
                        MatchTypes = types,
                        MatchValues = values,
                        NewValues = newValues,
                        Remarks = remarks,
                        ValidationErrors = validationErrors
                    },
                    transaction,
                    cancellationToken: cancellationToken));
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return (await GetBatchAsync(connection, batchId, cancellationToken))!;
    }

    public async Task<BulkUpdateBatchResponse?> ValidateAsync(
        Guid batchId,
        CancellationToken cancellationToken)
    {
        await using var central = connectionFactory.Create("Default");
        var batch = await GetBatchRecordAsync(central, batchId, cancellationToken);
        if (batch is null)
            return null;
        if (batch.Status is "Executing" or "Completed" or "PartiallyCompleted" or "RolledBack")
            throw new InvalidOperationException("This batch can no longer be validated.");

        var rules = await GetRulesAsync(batch.UpdateTypeId, cancellationToken);
        var rulesByType = rules.ToDictionary(rule => rule.MatchType, StringComparer.OrdinalIgnoreCase);
        foreach (var profileId in batch.TargetProfiles)
        {
            var rows = await central.QueryAsync<StagedRow>(
                new CommandDefinition(
                    """
                    SELECT row_number AS RowNumber, match_type AS MatchType,
                           match_value AS MatchValue, new_value AS NewValue,
                           source_error AS SourceError
                    FROM assetpulse.bulk_update_row
                    WHERE batch_id = @BatchId AND profile_id = @ProfileId
                    ORDER BY row_number;
                    """,
                    new { BatchId = batchId, ProfileId = profileId },
                    cancellationToken: cancellationToken));
            var records = rows.AsList();

            foreach (var group in records.GroupBy(row => row.MatchType, StringComparer.OrdinalIgnoreCase))
            {
                if (!rulesByType.TryGetValue(group.Key, out var rule))
                {
                    await MarkValidationErrorsAsync(
                        central, batchId, profileId, group.Select(row => row.RowNumber).ToArray(),
                        "Match criteria is not configured.", cancellationToken);
                    continue;
                }

                var existingTariffs = rule.ValidationRule == "ExistingTariffCode"
                    ? await GetDistinctExistingValuesAsync(
                        profileId, rule.TargetConnectionKind, rule.TargetSchema,
                        rule.TargetTable, rule.UpdateColumn, cancellationToken)
                    : null;
                foreach (var chunk in group.Chunk(1000))
                    await ValidateRowsAsync(
                        central, batchId, profileId, rule, chunk, existingTariffs, cancellationToken);
            }
        }

        await RefreshBatchCountsAsync(central, batchId, "Validated", cancellationToken);
        await central.ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM assetpulse.bulk_update_audit
            WHERE batch_id = @BatchId AND status IN ('Failed', 'Duplicate');

            INSERT INTO assetpulse.bulk_update_audit
            (
                batch_id, profile_id, row_number, update_type_id, file_name,
                match_value, new_value, status, actor, remarks, error_message
            )
            SELECT row.batch_id, row.profile_id, row.row_number, batch.update_type_id,
                   batch.file_name, row.match_value, row.new_value,
                   CASE WHEN row.validation_error ILIKE '%duplicate%' THEN 'Duplicate' ELSE 'Failed' END,
                   batch.uploaded_by, row.remarks, row.validation_error
            FROM assetpulse.bulk_update_row row
            JOIN assetpulse.bulk_update_batch batch ON batch.batch_id = row.batch_id
            WHERE row.batch_id = @BatchId AND row.validation_status = 'Failed';
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
        return await GetBatchAsync(central, batchId, cancellationToken);
    }

    public async Task<BulkUpdateBatchResponse?> ExecuteAsync(
        Guid batchId,
        string actor,
        CancellationToken cancellationToken)
    {
        await using var central = connectionFactory.Create("Default");
        var batch = await GetBatchRecordAsync(central, batchId, cancellationToken);
        if (batch is null)
            return null;
        if (batch.Status != "Validated")
            throw new InvalidOperationException("Validate the batch successfully before execution.");

        var rules = await GetRulesAsync(batch.UpdateTypeId, cancellationToken);
        var rulesByType = rules.ToDictionary(rule => rule.MatchType, StringComparer.OrdinalIgnoreCase);
        var started = DateTimeOffset.UtcNow;
        var claimed = await central.ExecuteAsync(new CommandDefinition(
            """
            UPDATE assetpulse.bulk_update_batch
            SET status = 'Executing', started_at_utc = @StartedAt, completed_at_utc = NULL,
                last_error = NULL
            WHERE batch_id = @BatchId AND status = 'Validated';
            """,
            new { BatchId = batchId, StartedAt = started },
            cancellationToken: cancellationToken));
        if (claimed != 1)
            throw new InvalidOperationException("This batch is already being processed or is no longer ready to execute.");

        try
        {
            foreach (var profileId in batch.TargetProfiles)
            {
                var totalValid = await central.ExecuteScalarAsync<long>(new CommandDefinition(
                    """
                    SELECT COUNT(*)
                    FROM assetpulse.bulk_update_row
                    WHERE batch_id = @BatchId AND profile_id = @ProfileId
                      AND validation_status = 'Valid' AND process_status = 'Pending';
                    """,
                    new { BatchId = batchId, ProfileId = profileId },
                    cancellationToken: cancellationToken));
                var totalBatches = (long)Math.Ceiling((double)totalValid / batch.BatchSize);
                var currentBatch = 0L;

                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var rows = (await central.QueryAsync<StagedRow>(
                        new CommandDefinition(
                            """
                            SELECT row_number AS RowNumber, match_type AS MatchType,
                                           match_value AS MatchValue, new_value AS NewValue,
                                           remarks AS Remarks
                            FROM assetpulse.bulk_update_row
                            WHERE batch_id = @BatchId AND profile_id = @ProfileId
                              AND validation_status = 'Valid' AND process_status = 'Pending'
                            ORDER BY row_number
                            LIMIT @BatchSize;
                            """,
                            new { BatchId = batchId, ProfileId = profileId, BatchSize = batch.BatchSize },
                            cancellationToken: cancellationToken))).AsList();
                    if (rows.Count == 0)
                        break;

                    currentBatch++;
                    await central.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE assetpulse.bulk_update_batch
                        SET current_batch = @CurrentBatch, total_batches = @TotalBatches
                        WHERE batch_id = @BatchId;
                        """,
                        new { BatchId = batchId, CurrentBatch = currentBatch, TotalBatches = totalBatches },
                        cancellationToken: cancellationToken));

                    foreach (var ruleGroup in rows.GroupBy(row => row.MatchType, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!rulesByType.TryGetValue(ruleGroup.Key, out var rule))
                        {
                            await MarkProcessFailedAsync(
                                central, batchId, profileId,
                                ruleGroup.Select(row => row.RowNumber).ToArray(),
                                "Match criteria is no longer configured.", actor, batch, cancellationToken);
                            continue;
                        }

                        await ExecuteRowsAsync(
                            central, batchId, profileId, batch, rule, ruleGroup.ToArray(), actor, cancellationToken);
                    }
                }
            }

            await RefreshBatchCountsAsync(central, batchId, "Completed", cancellationToken);
            var finalBatch = await GetBatchAsync(central, batchId, cancellationToken);
            if (finalBatch is null)
                return null;

            var finalStatus = finalBatch.FailedRecords > 0
                ? finalBatch.SuccessRecords > 0 ? "PartiallyCompleted" : "Failed"
                : "Completed";
            await central.ExecuteAsync(new CommandDefinition(
                """
                UPDATE assetpulse.bulk_update_batch
                SET status = @Status, completed_at_utc = NOW(),
                    processing_time_ms = @Duration
                WHERE batch_id = @BatchId;
                """,
                new
                {
                    BatchId = batchId,
                    Status = finalStatus,
                    Duration = (long)(DateTimeOffset.UtcNow - started).TotalMilliseconds
                },
                cancellationToken: cancellationToken));
            return await GetBatchAsync(central, batchId, cancellationToken);
        }
        catch (Exception ex)
        {
            await central.ExecuteAsync(new CommandDefinition(
                """
                UPDATE assetpulse.bulk_update_batch
                SET status = 'Failed', completed_at_utc = NOW(),
                    processing_time_ms = @Duration, last_error = @Error
                WHERE batch_id = @BatchId;
                """,
                new
                {
                    BatchId = batchId,
                    Duration = (long)(DateTimeOffset.UtcNow - started).TotalMilliseconds,
                    Error = Limit(ex.Message, 2000)
                },
                cancellationToken: CancellationToken.None));
            throw;
        }
    }

    public async Task<BulkUpdateBatchResponse?> GetStatusAsync(
        Guid batchId,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create("Default");
        return await GetBatchAsync(connection, batchId, cancellationToken);
    }

    public async Task<BulkUpdatePageResponse<BulkUpdateAuditResponse>> GetAuditAsync(
        Guid? batchId,
        string? profileId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create("Default");
        const string whereSql = """
            WHERE (@BatchId IS NULL OR batch_id = @BatchId)
              AND (@ProfileId IS NULL OR profile_id = @ProfileId)
              AND (@Status IS NULL OR status = @Status)
            """;
        var parameters = new
        {
            BatchId = batchId,
            ProfileId = string.IsNullOrWhiteSpace(profileId) ? null : profileId.Trim(),
            Status = string.IsNullOrWhiteSpace(status) ? null : status.Trim(),
            Offset = (long)(page - 1) * pageSize,
            PageSize = pageSize
        };
        var total = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            $"SELECT COUNT(*) FROM assetpulse.bulk_update_audit {whereSql};",
            parameters,
            cancellationToken: cancellationToken));
        var items = await connection.QueryAsync<BulkUpdateAuditResponse>(new CommandDefinition(
            $"""
            SELECT id AS Id, batch_id AS BatchId, profile_id AS ProfileId,
                   row_number AS RowNumber, update_type_id AS UpdateTypeId, file_name AS FileName,
                   match_value AS MatchValue, old_value AS OldValue, new_value AS NewValue,
                   status AS Status, process_date AS ProcessDate, actor AS Actor,
                   remarks AS Remarks, error_message AS ErrorMessage
            FROM assetpulse.bulk_update_audit
            {whereSql}
            ORDER BY process_date DESC, id DESC
            LIMIT @PageSize OFFSET @Offset;
            """,
            parameters,
            cancellationToken: cancellationToken));
        return new BulkUpdatePageResponse<BulkUpdateAuditResponse>(
            items.AsList(), total, page, pageSize);
    }

    public Task<byte[]> GetTemplateAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Bulk Update");
        var headers = new[] { "Match Type", "Existing Value", "New Value", "Remarks" };
        for (var index = 0; index < headers.Length; index++)
            sheet.Cell(1, index + 1).Value = headers[index];
        sheet.Cell(2, 1).Value = "Meter Number";
        sheet.Cell(2, 2).Value = "MT12345";
        sheet.Cell(2, 3).Value = "NEW_VALUE";
        sheet.Cell(2, 4).Value = "Optional note";
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return Task.FromResult(stream.ToArray());
    }

    public async Task<byte[]> ExportReportAsync(
        Guid batchId,
        string reportType,
        string format,
        CancellationToken cancellationToken)
    {
        var allowedReports = new[] { "audit", "execution", "failures", "duplicates" };
        if (!allowedReports.Contains(reportType, StringComparer.OrdinalIgnoreCase))
            throw new ArgumentException("Report type must be audit, execution, failures, or duplicates.");
        if (format is not ("xlsx" or "csv"))
            throw new ArgumentException("Report format must be xlsx or csv.");

        await using var connection = connectionFactory.Create("Default");
        var rows = (await connection.QueryAsync<ReportRow>(new CommandDefinition(
            """
            SELECT profile_id AS ProfileId, row_number AS RowNumber,
                   match_value AS MatchValue, old_value AS OldValue, new_value AS NewValue,
                   status AS Status, process_date AS ProcessDate, actor AS Actor,
                   remarks AS Remarks, error_message AS ErrorMessage
            FROM assetpulse.bulk_update_audit
            WHERE batch_id = @BatchId
              AND (@ReportType NOT IN ('failures', 'duplicates')
                   OR status = CASE @ReportType WHEN 'failures' THEN 'Failed' ELSE 'Duplicate' END)
            ORDER BY profile_id, row_number, id;
            """,
            new { BatchId = batchId, ReportType = reportType.ToLowerInvariant() },
            cancellationToken: cancellationToken))).AsList();

        if (format == "csv")
            return BuildCsv(rows);

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add(reportType);
        var headers = new[]
        {
            "Profile", "Row", "Match Value", "Old Value", "New Value", "Status",
            "Process Date", "Actor", "Remarks", "Error"
        };
        for (var index = 0; index < headers.Length; index++)
            sheet.Cell(1, index + 1).Value = headers[index];
        var rowIndex = 2;
        foreach (var row in rows)
        {
            var values = new object?[]
            {
                row.ProfileId, row.RowNumber, row.MatchValue, row.OldValue, row.NewValue,
                row.Status, row.ProcessDate, row.Actor, row.Remarks, row.ErrorMessage
            };
            for (var column = 0; column < values.Length; column++)
                sheet.Cell(rowIndex, column + 1).Value =
                    Convert.ToString(values[column], CultureInfo.InvariantCulture) ?? string.Empty;
            rowIndex++;
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        sheet.RangeUsed()?.SetAutoFilter();
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public async Task<BulkUpdateBatchResponse?> RollbackAsync(
        Guid batchId,
        string actor,
        CancellationToken cancellationToken)
    {
        await using var central = connectionFactory.Create("Default");
        var batch = await GetBatchRecordAsync(central, batchId, cancellationToken);
        if (batch is null)
            return null;
        if (batch.Status is "Uploaded" or "Validating" or "Validated" or "Executing")
            throw new InvalidOperationException("Only a completed or partially completed batch can be rolled back.");

        var unresolvedChanges = await central.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            SELECT COUNT(*)
            FROM assetpulse.bulk_update_change
            WHERE batch_id = @BatchId AND change_status = 'PartialFailure';
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));
        if (unresolvedChanges > 0)
            throw new InvalidOperationException(
                "This batch has changes requiring manual review; rollback is blocked to avoid overwriting unknown state.");

        var changes = (await central.QueryAsync<ChangeRow>(new CommandDefinition(
            """
            SELECT id AS Id, profile_id AS ProfileId,
                   target_connection_kind AS ConnectionKind, target_schema AS SchemaName,
                   target_table AS TableName, target_key_column AS KeyColumn,
                   target_key_value_after AS KeyValueAfter, update_column AS UpdateColumn,
                   old_value AS OldValue, new_value AS NewValue
            FROM assetpulse.bulk_update_change
            WHERE batch_id = @BatchId
              AND change_status IN ('Prepared', 'Applied', 'RollbackConflict')
              AND rolled_back_at_utc IS NULL
            ORDER BY CASE target_connection_kind WHEN 'Consumer' THEN 0 ELSE 1 END, id;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken))).AsList();

        foreach (var group in changes.GroupBy(change => new
                 {
                     change.ProfileId,
                     change.ConnectionKind,
                     change.SchemaName,
                     change.TableName,
                     change.KeyColumn,
                     change.UpdateColumn
                 }))
        {
            var target = connectionFactory.CreateForProfile(group.Key.ProfileId, group.Key.ConnectionKind);
            await target.OpenAsync(cancellationToken);
            await using (target)
            await using (var transaction = await target.BeginTransactionAsync(cancellationToken))
            {
                var config = new DynamicTarget(
                    group.Key.ConnectionKind,
                    group.Key.SchemaName,
                    group.Key.TableName,
                    group.Key.KeyColumn,
                    group.Key.UpdateColumn);
                var castType = await GetTargetCastTypeAsync(
                    target, transaction, config, cancellationToken);
                var sql = $"""
                    UPDATE {Qualified(config.SchemaName, config.TableName)} AS target
                    SET {Quote(config.UpdateColumn)} = change.old_value::{castType}
                    FROM unnest(@KeyValues::text[], @OldValues::text[], @NewValues::text[])
                         AS change(key_value, old_value, new_value)
                    WHERE target.{Quote(config.KeyColumn)}::text = change.key_value
                      AND target.{Quote(config.UpdateColumn)}::text = change.new_value
                    RETURNING target.{Quote(config.KeyColumn)}::text;
                    """;
                var items = group.ToArray();
                var updatedKeys = (await target.QueryAsync<string>(new CommandDefinition(
                    sql,
                    new
                    {
                        KeyValues = items.Select(item => item.KeyValueAfter).ToArray(),
                        OldValues = items.Select(item => item.OldValue).ToArray(),
                        NewValues = items.Select(item => item.NewValue).ToArray()
                    },
                    transaction,
                    cancellationToken: cancellationToken))).ToHashSet(StringComparer.Ordinal);
                var lookupKeys = items.SelectMany(item =>
                        string.Equals(item.KeyColumn, item.UpdateColumn, StringComparison.OrdinalIgnoreCase)
                            ? new[] { item.KeyValueAfter, item.OldValue }
                            : new[] { item.KeyValueAfter })
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();
                var valuesAfterRollback = (await target.QueryAsync<CurrentTargetValue>(new CommandDefinition(
                    $"""
                    SELECT target.{Quote(config.KeyColumn)}::text AS KeyValue,
                           target.{Quote(config.UpdateColumn)}::text AS CurrentValue
                    FROM {Qualified(config.SchemaName, config.TableName)} AS target
                    WHERE target.{Quote(config.KeyColumn)}::text = ANY(@KeyValues)
                    FOR UPDATE;
                    """,
                    new { KeyValues = lookupKeys },
                    transaction,
                    cancellationToken: cancellationToken))).ToDictionary(
                        item => item.KeyValue,
                        item => item.CurrentValue,
                        StringComparer.Ordinal);
                await transaction.CommitAsync(cancellationToken);

                foreach (var change in items)
                {
                    var rollbackKey = string.Equals(
                        change.KeyColumn,
                        change.UpdateColumn,
                        StringComparison.OrdinalIgnoreCase)
                        ? change.OldValue
                        : change.KeyValueAfter;
                    var alreadyRestored = valuesAfterRollback.TryGetValue(rollbackKey, out var currentValue) &&
                                          string.Equals(currentValue, change.OldValue, StringComparison.Ordinal);
                    var rolledBack = updatedKeys.Contains(change.KeyValueAfter) || alreadyRestored;
                    await central.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE assetpulse.bulk_update_change
                        SET change_status = @Status,
                            rolled_back_at_utc = CASE WHEN @RolledBack THEN NOW() ELSE rolled_back_at_utc END,
                            rollback_error = @Error
                        WHERE id = @Id;
                        """,
                        new
                        {
                            change.Id,
                            RolledBack = rolledBack,
                            Status = rolledBack ? "RolledBack" : "RollbackConflict",
                            Error = rolledBack
                                ? null
                                : "Current value no longer matches the batch value; no change was made."
                        },
                        cancellationToken: cancellationToken));
                }
            }
        }

        await central.ExecuteAsync(new CommandDefinition(
            """
            UPDATE assetpulse.bulk_update_row
            SET process_status = CASE
                WHEN EXISTS
                (
                    SELECT 1
                    FROM assetpulse.bulk_update_change c
                    WHERE c.batch_id = bulk_update_row.batch_id
                      AND c.profile_id = bulk_update_row.profile_id
                      AND c.row_number = bulk_update_row.row_number
                      AND c.change_status = 'RollbackConflict'
                ) THEN 'RollbackConflict'
                ELSE 'RolledBack'
            END
            WHERE batch_id = @BatchId
              AND process_status IN ('Success', 'RollbackConflict');
            UPDATE assetpulse.bulk_update_batch
            SET status = CASE
                    WHEN EXISTS
                    (
                        SELECT 1 FROM assetpulse.bulk_update_row
                        WHERE batch_id = @BatchId AND process_status = 'RollbackConflict'
                    ) THEN 'PartiallyRolledBack'
                    ELSE 'RolledBack'
                END,
                completed_at_utc = NOW()
            WHERE batch_id = @BatchId;
            UPDATE assetpulse.bulk_update_audit audit
            SET status = CASE
                    WHEN staged_row.process_status = 'RollbackConflict' THEN 'RollbackConflict'
                    ELSE 'RolledBack'
                END,
                actor = @Actor,
                process_date = NOW()
            FROM assetpulse.bulk_update_row staged_row
            WHERE audit.batch_id = @BatchId
              AND audit.status IN ('Success', 'RollbackConflict')
              AND staged_row.batch_id = audit.batch_id
              AND staged_row.profile_id = audit.profile_id
              AND staged_row.row_number = audit.row_number;
            """,
            new { BatchId = batchId, Actor = Limit(actor, 200) },
            cancellationToken: cancellationToken));
        return await GetBatchAsync(central, batchId, cancellationToken);
    }

    private async Task ValidateRowsAsync(
        NpgsqlConnection central,
        Guid batchId,
        string profileId,
        BulkUpdateRule rule,
        IReadOnlyList<StagedRow> rows,
        HashSet<string>? validTariffs,
        CancellationToken cancellationToken)
    {
        var errors = rows.ToDictionary(row => row.RowNumber, row =>
        {
            var rowErrors = new List<string>();
            if (!string.IsNullOrWhiteSpace(row.SourceError))
                rowErrors.Add(row.SourceError);
            return rowErrors;
        });
        var profiles = rows
            .Where(row => !string.IsNullOrWhiteSpace(row.MatchValue))
            .Select(row => row.MatchValue.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var primary = await LoadTargetsAsync(
            profileId, rule.TargetConnectionKind, rule.TargetSchema, rule.TargetTable,
            rule.MatchColumn, rule.UpdateColumn, rule.TargetKeyColumn, profiles, cancellationToken);
        var byMatch = primary.GroupBy(row => row.MatchValue, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.MatchValue))
                errors[row.RowNumber].Add("Match value is blank.");
            if (string.IsNullOrWhiteSpace(row.NewValue))
                errors[row.RowNumber].Add("New value is blank.");
            if (validTariffs is not null &&
                !string.IsNullOrWhiteSpace(row.NewValue) &&
                !validTariffs.Contains(row.NewValue.Trim()))
                errors[row.RowNumber].Add("Tariff code is not present in the selected seed's existing tariff values.");

            if (string.IsNullOrWhiteSpace(row.MatchValue))
                continue;
            if (!byMatch.TryGetValue(row.MatchValue.Trim(), out var matches) || matches.Length == 0)
            {
                errors[row.RowNumber].Add("No matching record was found in the selected seed.");
                continue;
            }
            if (!rule.AllowMultipleMatches && matches.Length != 1)
                errors[row.RowNumber].Add("The match is ambiguous; exactly one target record is required.");
        }

        var newValues = rows.Select(row => row.NewValue.Trim())
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (rule.ValidationRule == "UniqueNewValue" && newValues.Length > 0)
        {
            var targetsWithNewValues = await LoadTargetsAsync(
                profileId,
                rule.TargetConnectionKind,
                rule.TargetSchema,
                rule.TargetTable,
                rule.UpdateColumn,
                rule.UpdateColumn,
                rule.TargetKeyColumn,
                newValues,
                cancellationToken);
            foreach (var row in rows)
            {
                if (!byMatch.TryGetValue(row.MatchValue.Trim(), out var currentTargets))
                    continue;
                var currentKeys = currentTargets.Select(target => target.KeyValue)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (targetsWithNewValues.Any(target =>
                        string.Equals(target.MatchValue, row.NewValue.Trim(), StringComparison.OrdinalIgnoreCase) &&
                        !currentKeys.Contains(target.KeyValue)))
                    errors[row.RowNumber].Add("New value already exists in the target field.");
            }
        }

        if (rule.SecondaryConnectionKind is not null)
        {
            var oldValuesByRow = rows
                .Where(row => byMatch.TryGetValue(row.MatchValue.Trim(), out var matches) && matches.Length == 1)
                .Select(row => new
                {
                    row.RowNumber,
                    OldValue = byMatch[row.MatchValue.Trim()][0].OldValue
                })
                .Where(row => !string.IsNullOrWhiteSpace(row.OldValue))
                .ToArray();
            var repeatedOldValues = oldValuesByRow
                .GroupBy(row => row.OldValue, StringComparer.OrdinalIgnoreCase)
                .Where(group => group.Count() > 1)
                .SelectMany(group => group)
                .Select(row => row.RowNumber)
                .ToHashSet();
            var oldValues = rows
                .Where(row => byMatch.TryGetValue(row.MatchValue.Trim(), out var matches) && matches.Length == 1)
                .Select(row => byMatch[row.MatchValue.Trim()][0].OldValue)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var consumerMatches = oldValues.Length == 0
                ? []
                : await LoadTargetsAsync(
                    profileId,
                    rule.SecondaryConnectionKind,
                    rule.SecondarySchema!,
                    rule.SecondaryTable!,
                    rule.SecondaryMatchColumn!,
                    rule.SecondaryUpdateColumn!,
                    rule.SecondaryKeyColumn!,
                    oldValues,
                    cancellationToken);
            var consumersByKno = consumerMatches
                .GroupBy(target => target.MatchValue, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
            var existingNewKnos = await FindExistingValuesAsync(
                profileId,
                rule.SecondaryConnectionKind,
                rule.SecondarySchema!,
                rule.SecondaryTable!,
                rule.SecondaryUpdateColumn!,
                rows.Select(row => row.NewValue.Trim())
                    .Where(value => value.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray(),
                cancellationToken);

            foreach (var row in rows)
            {
                if (!byMatch.TryGetValue(row.MatchValue.Trim(), out var matches) || matches.Length != 1)
                    continue;

                var oldValue = matches[0].OldValue;
                if (repeatedOldValues.Contains(row.RowNumber))
                    errors[row.RowNumber].Add("Multiple input meter rows resolve to the same Consumer KNO.");
                else if (string.IsNullOrWhiteSpace(oldValue))
                    errors[row.RowNumber].Add("The meter record has no current KNO/consumer number to replace.");
                else if (!consumersByKno.TryGetValue(oldValue, out var matchCount) || matchCount != 1)
                    errors[row.RowNumber].Add("The linked Consumer KNO was not found uniquely.");
                else if (existingNewKnos.Contains(row.NewValue.Trim()) &&
                         !string.Equals(oldValue, row.NewValue.Trim(), StringComparison.OrdinalIgnoreCase))
                    errors[row.RowNumber].Add("New KNO already exists in the Consumer database.");
            }
        }

        var rowNumbers = rows.Select(row => row.RowNumber).ToArray();
        var statuses = rows.Select(row => errors[row.RowNumber].Count == 0 ? "Valid" : "Failed").ToArray();
        var messages = rows.Select(row => errors[row.RowNumber].Count == 0
            ? null
            : string.Join(" ", errors[row.RowNumber].Distinct(StringComparer.Ordinal))).ToArray();
        await UpdateRowValidationAsync(
            central, batchId, profileId, rowNumbers, statuses, messages, cancellationToken);
    }

    private async Task ExecuteRowsAsync(
        NpgsqlConnection central,
        Guid batchId,
        string profileId,
        BatchRecord batch,
        BulkUpdateRule rule,
        IReadOnlyList<StagedRow> rows,
        string actor,
        CancellationToken cancellationToken)
    {
        var primary = connectionFactory.CreateForProfile(profileId, rule.TargetConnectionKind);
        await primary.OpenAsync(cancellationToken);
        await using (primary)
        await using (var primaryTransaction = await primary.BeginTransactionAsync(cancellationToken))
        {
            NpgsqlConnection? secondary = null;
            NpgsqlTransaction? secondaryTransaction = null;
            var changes = new List<PreparedChange>();
            var primaryCommitted = false;
            var secondaryCommitted = false;
            try
            {
                var matches = rows.Select(row => row.MatchValue.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var primaryTargets = await LoadTargetsAsync(
                    primary, primaryTransaction, rule.TargetSchema, rule.TargetTable,
                    rule.MatchColumn, rule.UpdateColumn, rule.TargetKeyColumn, matches, cancellationToken);
                var byMatch = primaryTargets.GroupBy(item => item.MatchValue, StringComparer.OrdinalIgnoreCase)
                    .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);

                foreach (var row in rows)
                {
                    if (!byMatch.TryGetValue(row.MatchValue.Trim(), out var found) || found.Length == 0 ||
                        (!rule.AllowMultipleMatches && found.Length != 1))
                        throw new InvalidOperationException(
                            $"Target changed after validation at input row {row.RowNumber}; validate again.");

                    foreach (var target in found)
                    {
                        changes.Add(new PreparedChange(
                            row.RowNumber,
                            rule.TargetConnectionKind,
                            rule.TargetSchema,
                            rule.TargetTable,
                            rule.TargetKeyColumn,
                            target.KeyValue,
                            rule.UpdateColumn,
                            target.MatchValue,
                            target.OldValue,
                            row.NewValue.Trim()));
                    }
                }

                if (rule.SecondaryConnectionKind is not null)
                {
                    secondary = connectionFactory.CreateForProfile(profileId, rule.SecondaryConnectionKind);
                    await secondary.OpenAsync(cancellationToken);
                    secondaryTransaction = await secondary.BeginTransactionAsync(cancellationToken);
                    var oldValuesByRow = rows
                        .Select(row =>
                        {
                            var found = byMatch[row.MatchValue.Trim()];
                            return new
                            {
                                Row = row,
                                OldValue = found.Length == 1 ? found[0].OldValue : string.Empty
                            };
                        })
                        .ToArray();
                    var oldValues = oldValuesByRow.Select(item => item.OldValue).ToArray();
                    if (oldValues.Any(string.IsNullOrWhiteSpace) ||
                        oldValues.Distinct(StringComparer.OrdinalIgnoreCase).Count() != oldValues.Length)
                        throw new InvalidOperationException(
                            "Each uploaded meter must resolve to a different, non-empty current KNO.");

                    var consumerTargets = await LoadTargetsAsync(
                        secondary,
                        secondaryTransaction,
                        rule.SecondarySchema!,
                        rule.SecondaryTable!,
                        rule.SecondaryMatchColumn!,
                        rule.SecondaryUpdateColumn!,
                        rule.SecondaryKeyColumn!,
                        oldValues,
                        cancellationToken);
                    var consumersByKno = consumerTargets
                        .GroupBy(target => target.MatchValue, StringComparer.OrdinalIgnoreCase)
                        .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);
                    foreach (var item in oldValuesByRow)
                    {
                        var row = item.Row;
                        var oldValue = item.OldValue;
                        if (!consumersByKno.TryGetValue(oldValue, out var matchesForKno) ||
                            matchesForKno.Length != 1)
                            throw new InvalidOperationException(
                                $"The linked Consumer KNO changed after validation at input row {row.RowNumber}.");

                        var target = matchesForKno[0];
                        changes.Add(new PreparedChange(
                            row.RowNumber,
                            rule.SecondaryConnectionKind,
                            rule.SecondarySchema!,
                            rule.SecondaryTable!,
                            rule.SecondaryKeyColumn!,
                            string.Equals(
                                rule.SecondaryKeyColumn,
                                rule.SecondaryUpdateColumn,
                                StringComparison.OrdinalIgnoreCase)
                                ? row.NewValue.Trim()
                                : target.KeyValue,
                            rule.SecondaryUpdateColumn!,
                            target.MatchValue,
                            target.OldValue,
                            row.NewValue.Trim()));
                    }
                }

                await StorePreparedChangesAsync(central, batchId, profileId, changes, cancellationToken);
                await ApplyBatchUpdateAsync(primary, primaryTransaction, rule, rows, cancellationToken);
                if (secondary is not null && secondaryTransaction is not null)
                    await ApplySecondaryUpdateAsync(
                        secondary, secondaryTransaction, rule, rows, byMatch, cancellationToken);

                await primaryTransaction.CommitAsync(cancellationToken);
                primaryCommitted = true;
                if (secondaryTransaction is not null)
                {
                    await secondaryTransaction.CommitAsync(cancellationToken);
                    secondaryCommitted = true;
                }

                await central.ExecuteAsync(new CommandDefinition(
                    """
                    UPDATE assetpulse.bulk_update_change
                    SET change_status = 'Applied', changed_at_utc = NOW()
                    WHERE batch_id = @BatchId AND profile_id = @ProfileId
                      AND change_status = 'Prepared'
                      AND row_number = ANY(@RowNumbers);
                    UPDATE assetpulse.bulk_update_row
                    SET process_status = 'Success'
                    WHERE batch_id = @BatchId AND profile_id = @ProfileId
                      AND row_number = ANY(@RowNumbers);
                    INSERT INTO assetpulse.bulk_update_audit
                    (
                        batch_id, profile_id, row_number, update_type_id, file_name,
                        match_value, old_value, new_value, status, actor, remarks
                    )
                    SELECT r.batch_id, r.profile_id, r.row_number, @UpdateTypeId, @FileName,
                           r.match_value,
                           (SELECT c.old_value FROM assetpulse.bulk_update_change c
                            WHERE c.batch_id = r.batch_id AND c.profile_id = r.profile_id
                              AND c.row_number = r.row_number
                              AND c.target_connection_kind = @PrimaryConnection
                            ORDER BY c.id LIMIT 1),
                           r.new_value, 'Success', @Actor, r.remarks
                    FROM assetpulse.bulk_update_row r
                    WHERE r.batch_id = @BatchId AND r.profile_id = @ProfileId
                      AND r.row_number = ANY(@RowNumbers);
                    """,
                    new
                    {
                        BatchId = batchId,
                        ProfileId = profileId,
                        RowNumbers = rows.Select(row => row.RowNumber).ToArray(),
                        UpdateTypeId = batch.UpdateTypeId,
                        batch.FileName,
                        PrimaryConnection = rule.TargetConnectionKind,
                        Actor = Limit(actor, 200)
                    },
                    cancellationToken: cancellationToken));
            }
            catch (Exception ex)
            {
                var failureMessage = ex.Message;
                if (secondaryTransaction is not null && !secondaryCommitted)
                {
                    try
                    {
                        await secondaryTransaction.RollbackAsync(CancellationToken.None);
                    }
                    catch (Exception rollbackError)
                    {
                        failureMessage += $" Secondary rollback failed: {rollbackError.Message}";
                    }
                }
                if (!primaryCommitted)
                {
                    try
                    {
                        await primaryTransaction.RollbackAsync(CancellationToken.None);
                    }
                    catch (Exception rollbackError)
                    {
                        failureMessage += $" Primary rollback failed: {rollbackError.Message}";
                    }
                }

                var compensationSucceeded = changes.Count == 0;
                if (changes.Count > 0)
                {
                    try
                    {
                        await CompensateChangesAsync(
                            profileId,
                            changes,
                            rule.SecondaryConnectionKind,
                            CancellationToken.None);
                        compensationSucceeded = true;
                    }
                    catch (Exception compensationError)
                    {
                        failureMessage =
                            $"Cross-database update failed ({ex.Message}) and compensation failed " +
                            $"({compensationError.Message}); manual review is required.";
                    }
                }
                if (changes.Count > 0)
                {
                    await central.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE assetpulse.bulk_update_change
                        SET change_status = @ChangeStatus, rollback_error = @Error
                        WHERE batch_id = @BatchId AND profile_id = @ProfileId
                          AND change_status IN ('Prepared', 'Applied')
                          AND row_number = ANY(@RowNumbers);
                        """,
                        new
                        {
                            BatchId = batchId,
                            ProfileId = profileId,
                            RowNumbers = rows.Select(row => row.RowNumber).ToArray(),
                            ChangeStatus = compensationSucceeded ? "Failed" : "PartialFailure",
                            Error = Limit(failureMessage, 2000)
                        },
                        cancellationToken: CancellationToken.None));
                }
                await MarkProcessFailedAsync(
                    central, batchId, profileId, rows.Select(row => row.RowNumber).ToArray(),
                    failureMessage, actor, batch, CancellationToken.None);
                throw new InvalidOperationException(failureMessage, ex);
            }
            finally
            {
                if (secondaryTransaction is not null)
                    await secondaryTransaction.DisposeAsync();
                if (secondary is not null)
                    await secondary.DisposeAsync();
            }
        }
    }

    private async Task ApplyBatchUpdateAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        BulkUpdateRule rule,
        IReadOnlyList<StagedRow> rows,
        CancellationToken cancellationToken)
    {
        var target = new DynamicTarget(
            rule.TargetConnectionKind,
            rule.TargetSchema,
            rule.TargetTable,
            rule.MatchColumn,
            rule.UpdateColumn);
        var castType = await GetTargetCastTypeAsync(connection, transaction, target, cancellationToken);
        var sql = $"""
            UPDATE {Qualified(rule.TargetSchema, rule.TargetTable)} AS target
            SET {Quote(rule.UpdateColumn)} = changes.new_value::{castType}
            FROM unnest(@MatchValues::text[], @NewValues::text[])
                 AS changes(match_value, new_value)
            WHERE BTRIM(target.{Quote(rule.MatchColumn)}::text) = BTRIM(changes.match_value)
              AND target.{Quote(rule.UpdateColumn)}::text IS DISTINCT FROM changes.new_value;
            """;
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                MatchValues = rows.Select(row => row.MatchValue.Trim()).ToArray(),
                NewValues = rows.Select(row => row.NewValue.Trim()).ToArray()
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private async Task ApplySecondaryUpdateAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        BulkUpdateRule rule,
        IReadOnlyList<StagedRow> rows,
        IReadOnlyDictionary<string, TargetRow[]> primaryTargets,
        CancellationToken cancellationToken)
    {
        var secondary = new DynamicTarget(
            rule.SecondaryConnectionKind!,
            rule.SecondarySchema!,
            rule.SecondaryTable!,
            rule.SecondaryMatchColumn!,
            rule.SecondaryUpdateColumn!);
        var castType = await GetTargetCastTypeAsync(connection, transaction, secondary, cancellationToken);
        var oldValues = rows
            .Select(row => primaryTargets[row.MatchValue.Trim()][0].OldValue)
            .ToArray();
        var sql = $"""
            UPDATE {Qualified(rule.SecondarySchema!, rule.SecondaryTable!)} AS target
            SET {Quote(rule.SecondaryUpdateColumn!)} = changes.new_value::{castType}
            FROM unnest(@OldValues::text[], @NewValues::text[])
                 AS changes(old_value, new_value)
            WHERE BTRIM(target.{Quote(rule.SecondaryMatchColumn!)}::text) = BTRIM(changes.old_value)
              AND target.{Quote(rule.SecondaryUpdateColumn!)}::text IS DISTINCT FROM changes.new_value;
            """;
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                OldValues = oldValues,
                NewValues = rows.Select(row => row.NewValue.Trim()).ToArray()
            },
            transaction,
            cancellationToken: cancellationToken));
    }

    private async Task CompensateChangesAsync(
        string profileId,
        IReadOnlyCollection<PreparedChange> changes,
        string? secondaryConnectionKind,
        CancellationToken cancellationToken)
    {
        var orderedChanges = secondaryConnectionKind is null
            ? changes
            : changes.OrderBy(change =>
                string.Equals(
                    change.ConnectionKind,
                    secondaryConnectionKind,
                    StringComparison.OrdinalIgnoreCase) ? 0 : 1).ToArray();
        foreach (var group in orderedChanges.GroupBy(change => new
                 {
                     change.ConnectionKind,
                     change.SchemaName,
                     change.TableName,
                     change.KeyColumn,
                     change.UpdateColumn
                 }))
        {
            var target = connectionFactory.CreateForProfile(profileId, group.Key.ConnectionKind);
            await target.OpenAsync(cancellationToken);
            await using (target)
            await using (var transaction = await target.BeginTransactionAsync(cancellationToken))
            {
                var config = new DynamicTarget(
                    group.Key.ConnectionKind,
                    group.Key.SchemaName,
                    group.Key.TableName,
                    group.Key.KeyColumn,
                    group.Key.UpdateColumn);
                var castType = await GetTargetCastTypeAsync(target, transaction, config, cancellationToken);
                var items = group.ToArray();
                var lookupKeys = items.SelectMany(item =>
                        string.Equals(item.KeyColumn, item.UpdateColumn, StringComparison.OrdinalIgnoreCase)
                            ? new[] { item.KeyValueAfter, item.OldValue }
                            : new[] { item.KeyValueAfter })
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();
                var currentValues = await target.QueryAsync<CurrentTargetValue>(new CommandDefinition(
                    $"""
                    SELECT target.{Quote(config.KeyColumn)}::text AS KeyValue,
                           target.{Quote(config.UpdateColumn)}::text AS CurrentValue
                    FROM {Qualified(config.SchemaName, config.TableName)} AS target
                    WHERE target.{Quote(config.KeyColumn)}::text = ANY(@KeyValues)
                    FOR UPDATE;
                    """,
                    new { KeyValues = lookupKeys },
                    transaction,
                    cancellationToken: cancellationToken));
                var valuesByKey = currentValues.ToDictionary(
                    item => item.KeyValue,
                    item => item.CurrentValue,
                    StringComparer.Ordinal);
                var needsRestore = new List<PreparedChange>();
                foreach (var item in items)
                {
                    var foundCurrentValue = valuesByKey.TryGetValue(item.KeyValueAfter, out var currentValue);
                    if (!foundCurrentValue &&
                        string.Equals(item.KeyColumn, item.UpdateColumn, StringComparison.OrdinalIgnoreCase) &&
                        valuesByKey.TryGetValue(item.OldValue, out currentValue))
                        foundCurrentValue = true;
                    if (!foundCurrentValue || currentValue is null)
                        throw new InvalidOperationException("Compensation could not find a target row.");
                    if (string.Equals(currentValue, item.OldValue, StringComparison.Ordinal))
                        continue;
                    if (!string.Equals(currentValue, item.NewValue, StringComparison.Ordinal))
                        throw new InvalidOperationException(
                            "Compensation found a target value changed by another operation.");
                    needsRestore.Add(item);
                }

                if (needsRestore.Count > 0)
                {
                    var restoreItems = needsRestore.ToArray();
                    var updatedCount = await target.ExecuteAsync(new CommandDefinition(
                        $"""
                        UPDATE {Qualified(config.SchemaName, config.TableName)} AS target
                        SET {Quote(config.UpdateColumn)} = changes.old_value::{castType}
                        FROM unnest(@KeyValues::text[], @OldValues::text[], @NewValues::text[])
                             AS changes(key_value, old_value, new_value)
                        WHERE target.{Quote(config.KeyColumn)}::text = changes.key_value
                          AND target.{Quote(config.UpdateColumn)}::text = changes.new_value;
                        """,
                        new
                        {
                            KeyValues = restoreItems.Select(item => item.KeyValueAfter).ToArray(),
                            OldValues = restoreItems.Select(item => item.OldValue).ToArray(),
                            NewValues = restoreItems.Select(item => item.NewValue).ToArray()
                        },
                        transaction,
                        cancellationToken: cancellationToken));
                    if (updatedCount != restoreItems.Length)
                        throw new InvalidOperationException(
                            "Compensation did not restore every committed target row.");
                }
                await transaction.CommitAsync(cancellationToken);
            }
        }
    }

    private async Task<List<TargetRow>> LoadTargetsAsync(
        string profileId,
        string connectionKind,
        string schema,
        string table,
        string matchColumn,
        string updateColumn,
        string keyColumn,
        string[] matchValues,
        CancellationToken cancellationToken)
    {
        var connection = connectionFactory.CreateForProfile(profileId, connectionKind);
        await using (connection)
        {
            await connection.OpenAsync(cancellationToken);
            return await LoadTargetsAsync(
                connection, null, schema, table, matchColumn, updateColumn, keyColumn,
                matchValues, cancellationToken);
        }
    }

    private static async Task<List<TargetRow>> LoadTargetsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        string schema,
        string table,
        string matchColumn,
        string updateColumn,
        string keyColumn,
        string[] matchValues,
        CancellationToken cancellationToken)
    {
        if (matchValues.Length == 0)
            return [];
        ValidateIdentifiers(schema, table, matchColumn, updateColumn, keyColumn);
        var forUpdate = transaction is null ? string.Empty : "FOR UPDATE";
        var sql = $"""
            SELECT BTRIM(target.{Quote(matchColumn)}::text) AS MatchValue,
                   target.{Quote(updateColumn)}::text AS OldValue,
                   target.{Quote(keyColumn)}::text AS KeyValue
            FROM {Qualified(schema, table)} AS target
            WHERE BTRIM(target.{Quote(matchColumn)}::text) = ANY(@MatchValues)
            {forUpdate};
            """;
        var results = await connection.QueryAsync<TargetRow>(new CommandDefinition(
            sql,
            new { MatchValues = matchValues.Select(value => value.Trim()).ToArray() },
            transaction,
            cancellationToken: cancellationToken));
        return results.AsList();
    }

    private async Task<HashSet<string>> GetDistinctExistingValuesAsync(
        string profileId,
        string connectionKind,
        string schema,
        string table,
        string column,
        CancellationToken cancellationToken)
    {
        ValidateIdentifiers(schema, table, column);
        var connection = connectionFactory.CreateForProfile(profileId, connectionKind);
        await using (connection)
        {
            var values = await connection.QueryAsync<string>(new CommandDefinition(
                $"""
                SELECT DISTINCT BTRIM(target.{Quote(column)}::text)
                FROM {Qualified(schema, table)} AS target
                WHERE target.{Quote(column)} IS NOT NULL
                  AND BTRIM(target.{Quote(column)}::text) <> '';
                """,
                cancellationToken: cancellationToken));
            return values.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    }

    private async Task<HashSet<string>> FindExistingValuesAsync(
        string profileId,
        string connectionKind,
        string schema,
        string table,
        string column,
        string[] values,
        CancellationToken cancellationToken)
    {
        ValidateIdentifiers(schema, table, column);
        var connection = connectionFactory.CreateForProfile(profileId, connectionKind);
        await using (connection)
        {
            var result = await connection.QueryAsync<string>(new CommandDefinition(
                $"""
                SELECT DISTINCT BTRIM(target.{Quote(column)}::text)
                FROM {Qualified(schema, table)} target
                WHERE BTRIM(target.{Quote(column)}::text) = ANY(@Values);
                """,
                new { Values = values },
                cancellationToken: cancellationToken));
            return result.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    }

    private async Task StorePreparedChangesAsync(
        NpgsqlConnection central,
        Guid batchId,
        string profileId,
        IReadOnlyCollection<PreparedChange> changes,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO assetpulse.bulk_update_change
            (
                batch_id, profile_id, row_number, target_connection_kind, target_schema,
                target_table, target_key_column, target_key_value_after, update_column,
                match_value, old_value, new_value, change_status
            )
            SELECT @BatchId, @ProfileId, staged.row_number, staged.connection_kind,
                   staged.schema_name, staged.table_name, staged.key_column,
                   staged.key_value_after, staged.update_column, staged.match_value,
                   staged.old_value, staged.new_value, 'Prepared'
            FROM unnest(
                @RowNumbers::bigint[],
                @ConnectionKinds::text[],
                @SchemaNames::text[],
                @TableNames::text[],
                @KeyColumns::text[],
                @KeyValuesAfter::text[],
                @UpdateColumns::text[],
                @MatchValues::text[],
                @OldValues::text[],
                @NewValues::text[]
            ) AS staged(
                row_number, connection_kind, schema_name, table_name, key_column,
                key_value_after, update_column, match_value, old_value, new_value
            );
            """;
        var items = changes.ToArray();
        await central.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                BatchId = batchId,
                ProfileId = profileId,
                RowNumbers = items.Select(change => change.RowNumber).ToArray(),
                ConnectionKinds = items.Select(change => change.ConnectionKind).ToArray(),
                SchemaNames = items.Select(change => change.SchemaName).ToArray(),
                TableNames = items.Select(change => change.TableName).ToArray(),
                KeyColumns = items.Select(change => change.KeyColumn).ToArray(),
                KeyValuesAfter = items.Select(change => change.KeyValueAfter).ToArray(),
                UpdateColumns = items.Select(change => change.UpdateColumn).ToArray(),
                MatchValues = items.Select(change => change.MatchValue).ToArray(),
                OldValues = items.Select(change => change.OldValue).ToArray(),
                NewValues = items.Select(change => change.NewValue).ToArray()
            },
            cancellationToken: cancellationToken));
    }

    private async Task MarkProcessFailedAsync(
        NpgsqlConnection central,
        Guid batchId,
        string profileId,
        long[] rowNumbers,
        string error,
        string actor,
        BatchRecord batch,
        CancellationToken cancellationToken)
    {
        var safeError = Limit(error, 2000);
        const string sql = """
            UPDATE assetpulse.bulk_update_row
            SET process_status = 'Failed'
            WHERE batch_id = @BatchId AND profile_id = @ProfileId
              AND row_number = ANY(@RowNumbers);
            INSERT INTO assetpulse.bulk_update_audit
            (
                batch_id, profile_id, row_number, update_type_id, file_name,
                match_value, new_value, status, actor, remarks, error_message
            )
            SELECT r.batch_id, r.profile_id, r.row_number, @UpdateTypeId, @FileName,
                   r.match_value, r.new_value, 'Failed', @Actor, r.remarks, @Error
            FROM assetpulse.bulk_update_row r
            WHERE r.batch_id = @BatchId AND r.profile_id = @ProfileId
              AND r.row_number = ANY(@RowNumbers);
            """;
        await central.ExecuteAsync(new CommandDefinition(
            sql,
            new
            {
                BatchId = batch.BatchId,
                ProfileId = profileId,
                RowNumbers = rowNumbers,
                UpdateTypeId = batch.UpdateTypeId,
                batch.FileName,
                Actor = Limit(actor, 200),
                Error = safeError
            },
            cancellationToken: cancellationToken));
    }

    private async Task MarkValidationErrorsAsync(
        NpgsqlConnection central,
        Guid batchId,
        string profileId,
        long[] rowNumbers,
        string error,
        CancellationToken cancellationToken)
    {
        await central.ExecuteAsync(new CommandDefinition(
            """
            UPDATE assetpulse.bulk_update_row
            SET validation_status = 'Failed', validation_error = @Error
            WHERE batch_id = @BatchId AND profile_id = @ProfileId
              AND row_number = ANY(@RowNumbers);
            """,
            new { BatchId = batchId, ProfileId = profileId, RowNumbers = rowNumbers, Error = error },
            cancellationToken: cancellationToken));
    }

    private static async Task UpdateRowValidationAsync(
        NpgsqlConnection central,
        Guid batchId,
        string profileId,
        long[] rowNumbers,
        string[] statuses,
        string?[] messages,
        CancellationToken cancellationToken)
    {
        await central.ExecuteAsync(new CommandDefinition(
            """
            UPDATE assetpulse.bulk_update_row AS row
            SET validation_status = result.status,
                validation_error = result.message
            FROM unnest(@RowNumbers::bigint[], @Statuses::text[], @Messages::text[])
                 AS result(row_number, status, message)
            WHERE row.batch_id = @BatchId
              AND row.profile_id = @ProfileId
              AND row.row_number = result.row_number;
            """,
            new
            {
                BatchId = batchId,
                ProfileId = profileId,
                RowNumbers = rowNumbers,
                Statuses = statuses,
                Messages = messages
            },
            cancellationToken: cancellationToken));
    }

    private static async Task RefreshBatchCountsAsync(
        NpgsqlConnection connection,
        Guid batchId,
        string status,
        CancellationToken cancellationToken)
    {
        await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE assetpulse.bulk_update_batch batch
            SET status = @Status,
                success_records = stats.success_count,
                failed_records = stats.failed_count,
                duplicate_records = stats.duplicate_count,
                pending_records = stats.pending_count,
                total_records = stats.total_count,
                total_batches = CEIL(stats.total_count::numeric / batch.batch_size)::bigint
            FROM
            (
                SELECT batch_id,
                       COUNT(*) AS total_count,
                       COUNT(*) FILTER (WHERE process_status = 'Success') AS success_count,
                       COUNT(*) FILTER (
                           WHERE validation_status = 'Failed' OR process_status = 'Failed'
                       ) AS failed_count,
                       COUNT(*) FILTER (
                           WHERE validation_error ILIKE '%duplicate%'
                       ) AS duplicate_count,
                       COUNT(*) FILTER (
                           WHERE process_status = 'Pending' AND validation_status = 'Valid'
                       ) AS pending_count
                FROM assetpulse.bulk_update_row
                WHERE batch_id = @BatchId
                GROUP BY batch_id
            ) stats
            WHERE batch.batch_id = stats.batch_id;
            """,
            new { BatchId = batchId, Status = status },
            cancellationToken: cancellationToken));
    }

    private static async Task<string> GetTargetCastTypeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        DynamicTarget target,
        CancellationToken cancellationToken)
    {
        ValidateIdentifiers(target.SchemaName, target.TableName, target.KeyColumn, target.UpdateColumn);
        var dataType = await connection.ExecuteScalarAsync<string?>(new CommandDefinition(
            """
            SELECT data_type
            FROM information_schema.columns
            WHERE table_schema = @SchemaName
              AND table_name = @TableName
              AND column_name = @ColumnName;
            """,
            new
            {
                target.SchemaName,
                target.TableName,
                ColumnName = target.UpdateColumn
            },
            transaction,
            cancellationToken: cancellationToken));
        return dataType?.ToLowerInvariant() switch
        {
            "character varying" => "varchar",
            "character" => "char",
            "text" => "text",
            "smallint" => "smallint",
            "integer" => "integer",
            "bigint" => "bigint",
            "numeric" => "numeric",
            "decimal" => "decimal",
            "real" => "real",
            "double precision" => "double precision",
            "boolean" => "boolean",
            _ => throw new InvalidOperationException(
                $"The configured target column {target.TableName}.{target.UpdateColumn} has an unsupported data type.")
        };
    }

    private async Task<List<BulkUpdateRule>> GetRulesAsync(
        string updateTypeId,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.Create("Default");
        var rows = await connection.QueryAsync<BulkUpdateRule>(new CommandDefinition(
            """
            SELECT id AS Id, update_type_id AS UpdateTypeId, match_type AS MatchType,
                   match_label AS MatchLabel, target_connection_kind AS TargetConnectionKind,
                   target_schema AS TargetSchema, target_table AS TargetTable,
                   match_column AS MatchColumn, update_column AS UpdateColumn,
                   target_key_column AS TargetKeyColumn, validation_rule AS ValidationRule,
                   allow_multiple_matches AS AllowMultipleMatches,
                   input_match_aliases AS InputMatchAliases,
                   input_new_value_aliases AS InputNewValueAliases,
                   input_remarks_aliases AS InputRemarksAliases,
                   secondary_connection_kind AS SecondaryConnectionKind,
                   secondary_schema AS SecondarySchema, secondary_table AS SecondaryTable,
                   secondary_match_column AS SecondaryMatchColumn,
                   secondary_update_column AS SecondaryUpdateColumn,
                   secondary_key_column AS SecondaryKeyColumn,
                   secondary_match_source AS SecondaryMatchSource
            FROM assetpulse.bulk_update_master
            WHERE update_type_id = @UpdateTypeId AND is_active
            ORDER BY match_label;
            """,
            new { UpdateTypeId = updateTypeId },
            cancellationToken: cancellationToken));
        var result = rows.AsList();
        foreach (var rule in result)
            ValidateRule(rule);
        return result;
    }

    private static void ValidateRule(BulkUpdateRule rule)
    {
        ValidateIdentifiers(
            rule.TargetSchema, rule.TargetTable, rule.MatchColumn, rule.UpdateColumn, rule.TargetKeyColumn);
        if (rule.TargetSchema != "public")
            throw new InvalidOperationException("Bulk update configuration may target only the public schema.");
        if (rule.TargetConnectionKind is not ("Default" or "Consumer" or "MDMS"))
            throw new InvalidOperationException("Bulk update configuration contains an unsupported connection kind.");
        if (rule.SecondaryConnectionKind is null)
            return;
        ValidateIdentifiers(
            rule.SecondarySchema!, rule.SecondaryTable!, rule.SecondaryMatchColumn!,
            rule.SecondaryUpdateColumn!, rule.SecondaryKeyColumn!);
        if (rule.SecondarySchema != "public" || rule.SecondaryMatchSource != "PrimaryOldValue")
            throw new InvalidOperationException("Bulk update secondary target configuration is invalid.");
    }

    private async Task<BatchRecord?> GetBatchRecordAsync(
        NpgsqlConnection connection,
        Guid batchId,
        CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<BatchRecord>(new CommandDefinition(
            """
            SELECT batch_id AS BatchId, file_name AS FileName, update_type_id AS UpdateTypeId,
                   uploaded_by AS UploadedBy,
                   target_profiles AS TargetProfiles, status AS Status, batch_size AS BatchSize
            FROM assetpulse.bulk_update_batch
            WHERE batch_id = @BatchId;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));

    private async Task<BulkUpdateBatchResponse?> GetBatchAsync(
        NpgsqlConnection connection,
        Guid batchId,
        CancellationToken cancellationToken) =>
        await connection.QuerySingleOrDefaultAsync<BulkUpdateBatchResponse>(new CommandDefinition(
            """
            SELECT batch_id AS BatchId, file_name AS FileName, update_type_id AS UpdateTypeId,
                   status AS Status, target_profiles AS TargetProfiles, batch_size AS BatchSize,
                   total_records AS TotalRecords, success_records AS SuccessRecords,
                   failed_records AS FailedRecords, duplicate_records AS DuplicateRecords,
                   pending_records AS PendingRecords, current_batch AS CurrentBatch,
                   total_batches AS TotalBatches, uploaded_at_utc AS UploadedAtUtc,
                   started_at_utc AS StartedAtUtc, completed_at_utc AS CompletedAtUtc,
                   processing_time_ms AS ProcessingTimeMs, last_error AS LastError
            FROM assetpulse.bulk_update_batch
            WHERE batch_id = @BatchId;
            """,
            new { BatchId = batchId },
            cancellationToken: cancellationToken));

    private static List<ParsedBulkRow> ParseFile(
        Stream stream,
        string extension,
        IReadOnlyList<BulkUpdateRule> rules,
        BulkUpdateRule? selectedRule)
    {
        var result = new List<ParsedBulkRow>();
        long rowNumber = 0;
        if (extension == ".csv")
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, true, 65536, leaveOpen: true);
            using var parser = new TextFieldParser(reader)
            {
                TextFieldType = FieldType.Delimited,
                HasFieldsEnclosedInQuotes = true,
                TrimWhiteSpace = false
            };
            parser.SetDelimiters(",");
            if (parser.EndOfData)
                return result;
            var headers = parser.ReadFields() ?? [];
            var mapping = ResolveColumns(headers, rules, selectedRule);
            if (mapping is null)
                return result;
            while (!parser.EndOfData)
            {
                var fields = parser.ReadFields() ?? [];
                if (fields.All(string.IsNullOrWhiteSpace))
                    continue;
                rowNumber++;
                result.Add(ToParsedRow(rowNumber, fields, mapping));
                if (rowNumber > MaximumUploadRows)
                    break;
            }
            return result;
        }

        using var excelReader = ExcelReaderFactory.CreateReader(stream);
        do
        {
            if (!excelReader.Read())
                continue;
            var headers = Enumerable.Range(0, excelReader.FieldCount)
                .Select(index => CellText(excelReader.GetValue(index)))
                .ToArray();
            var mapping = ResolveColumns(headers, rules, selectedRule);
            if (mapping is null)
                continue;

            while (excelReader.Read())
            {
                var fields = Enumerable.Range(0, excelReader.FieldCount)
                    .Select(index => CellText(excelReader.GetValue(index)))
                    .ToArray();
                if (fields.All(string.IsNullOrWhiteSpace))
                    continue;
                rowNumber++;
                result.Add(ToParsedRow(rowNumber, fields, mapping));
                if (rowNumber > MaximumUploadRows)
                    return result;
            }
        } while (excelReader.NextResult());
        return result;
    }

    private static ColumnMapping? ResolveColumns(
        IReadOnlyList<string> headers,
        IReadOnlyList<BulkUpdateRule> rules,
        BulkUpdateRule? selectedRule)
    {
        var normalizedHeaders = headers.Select(NormalizeHeader).ToArray();
        var matchTypeIndex = Array.IndexOf(normalizedHeaders, "matchtype");
        var standardMatchIndex = Array.IndexOf(normalizedHeaders, "existingvalue");
        var standardNewIndex = Array.IndexOf(normalizedHeaders, "newvalue");
        var standardRemarksIndex = Array.IndexOf(normalizedHeaders, "remarks");
        var newColumnIndex = standardNewIndex;
        var matchColumnIndex = standardMatchIndex;

        if (selectedRule is not null)
        {
            if (matchColumnIndex < 0)
                matchColumnIndex = FindHeaderIndex(normalizedHeaders, selectedRule.InputMatchAliases);
            if (newColumnIndex < 0)
                newColumnIndex = FindHeaderIndex(normalizedHeaders, selectedRule.InputNewValueAliases);
            return matchColumnIndex >= 0 && newColumnIndex >= 0
                ? new ColumnMapping(selectedRule, matchTypeIndex, matchColumnIndex, newColumnIndex, standardRemarksIndex)
                : null;
        }

        if (matchTypeIndex >= 0 && standardMatchIndex >= 0 && standardNewIndex >= 0)
            return new ColumnMapping(null, matchTypeIndex, standardMatchIndex, standardNewIndex, standardRemarksIndex)
            {
                AllRules = rules
            };

        var matches = rules
            .Select(rule => new
            {
                Rule = rule,
                MatchIndex = FindHeaderIndex(normalizedHeaders, rule.InputMatchAliases),
                NewIndex = FindHeaderIndex(normalizedHeaders, rule.InputNewValueAliases)
            })
            .Where(candidate => candidate.MatchIndex >= 0 && candidate.NewIndex >= 0)
            .ToArray();
        return matches.Length == 1
            ? new ColumnMapping(matches[0].Rule, -1, matches[0].MatchIndex, matches[0].NewIndex, standardRemarksIndex)
            : null;
    }

    private static ParsedBulkRow ToParsedRow(
        long rowNumber,
        IReadOnlyList<string> fields,
        ColumnMapping mapping)
    {
        var actualRule = mapping.Rule;
        if (actualRule is null)
        {
            var matchTypeValue = mapping.MatchTypeIndex < fields.Count
                ? NormalizeHeader(fields[mapping.MatchTypeIndex])
                : string.Empty;
            actualRule = mapping.AllRules?.FirstOrDefault(rule =>
                NormalizeHeader(rule.MatchType) == matchTypeValue ||
                NormalizeHeader(rule.MatchLabel) == matchTypeValue ||
                NormalizeHeader(rule.MatchLabel.Replace(" Number", string.Empty, StringComparison.OrdinalIgnoreCase)) == matchTypeValue);
            if (actualRule is null)
            {
                var invalidMatchType = mapping.MatchTypeIndex < fields.Count
                    ? fields[mapping.MatchTypeIndex]
                    : string.Empty;
                var invalidMatchValue = mapping.MatchColumnIndex < fields.Count
                    ? fields[mapping.MatchColumnIndex]
                    : string.Empty;
                var invalidNewValue = mapping.NewValueColumnIndex < fields.Count
                    ? fields[mapping.NewValueColumnIndex]
                    : string.Empty;
                var invalidRemarks = mapping.RemarksColumnIndex >= 0 && mapping.RemarksColumnIndex < fields.Count
                    ? fields[mapping.RemarksColumnIndex]
                    : string.Empty;
                return new ParsedBulkRow(
                    rowNumber,
                    Limit(invalidMatchType, 80),
                    invalidMatchValue,
                    invalidNewValue,
                    invalidRemarks,
                    "Match Type is not configured.");
            }
        }

        var matchValue = mapping.MatchColumnIndex < fields.Count ? fields[mapping.MatchColumnIndex] : string.Empty;
        var newValue = mapping.NewValueColumnIndex < fields.Count ? fields[mapping.NewValueColumnIndex] : string.Empty;
        var remarks = mapping.RemarksColumnIndex >= 0 && mapping.RemarksColumnIndex < fields.Count
            ? fields[mapping.RemarksColumnIndex]
            : string.Empty;
        return new ParsedBulkRow(rowNumber, actualRule.MatchType, matchValue, newValue, remarks);
    }

    private static int FindHeaderIndex(IReadOnlyList<string> normalizedHeaders, IReadOnlyList<string> aliases)
    {
        var normalizedAliases = aliases.Select(NormalizeHeader).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < normalizedHeaders.Count; index++)
        {
            if (normalizedAliases.Contains(normalizedHeaders[index]))
                return index;
        }
        return -1;
    }

    private static string NormalizeHeader(string value) =>
        new(value.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    private static string CellText(object? value) => value switch
    {
        null => string.Empty,
        double number => number.ToString("0.################", CultureInfo.InvariantCulture),
        decimal number => number.ToString(CultureInfo.InvariantCulture),
        DateTime date => date.ToString("O", CultureInfo.InvariantCulture),
        _ => Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim() ?? string.Empty
    };

    private static byte[] BuildCsv(IEnumerable<ReportRow> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Profile,Row,Match Value,Old Value,New Value,Status,Process Date,Actor,Remarks,Error");
        foreach (var row in rows)
        {
            var values = new[]
            {
                row.ProfileId, row.RowNumber.ToString(CultureInfo.InvariantCulture), row.MatchValue,
                row.OldValue ?? string.Empty, row.NewValue, row.Status,
                row.ProcessDate.ToString("O", CultureInfo.InvariantCulture), row.Actor,
                row.Remarks, row.ErrorMessage ?? string.Empty
            };
            builder.AppendLine(string.Join(",", values.Select(CsvEscape)));
        }
        return new UTF8Encoding(true).GetBytes(builder.ToString());
    }

    private static string CsvEscape(string value) =>
        "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static string Quote(string identifier)
    {
        if (!IdentifierPattern.IsMatch(identifier))
            throw new InvalidOperationException($"Invalid configured SQL identifier '{identifier}'.");
        return "\"" + identifier + "\"";
    }

    private static string Qualified(string schema, string table) =>
        $"{Quote(schema)}.{Quote(table)}";

    private static void ValidateIdentifiers(params string[] identifiers)
    {
        if (identifiers.Any(identifier => !IdentifierPattern.IsMatch(identifier)))
            throw new InvalidOperationException("Bulk update configuration contains an invalid SQL identifier.");
    }

    private static string Limit(string? value, int maximumLength)
    {
        var safeValue = value?.Trim() ?? string.Empty;
        return safeValue.Length <= maximumLength ? safeValue : safeValue[..maximumLength];
    }

    private sealed record TypeRuleRow(
        string Id,
        string Label,
        string Description,
        string? MatchTypeId,
        string? MatchLabel);

    private sealed record BatchRecord(
        Guid BatchId,
        string FileName,
        string UpdateTypeId,
        string UploadedBy,
        string[] TargetProfiles,
        string Status,
        int BatchSize);

    private sealed record StagedRow(
        long RowNumber,
        string MatchType,
        string MatchValue,
        string NewValue,
        string Remarks = "",
        string? SourceError = null);

    private sealed record TargetRow(string MatchValue, string OldValue, string KeyValue);

    private sealed record CurrentTargetValue(string KeyValue, string CurrentValue);

    private sealed record ParsedBulkRow(
        long RowNumber,
        string MatchType,
        string MatchValue,
        string NewValue,
        string Remarks,
        string? SourceError = null);

    private sealed record ColumnMapping(
        BulkUpdateRule? Rule,
        int MatchTypeIndex,
        int MatchColumnIndex,
        int NewValueColumnIndex,
        int RemarksColumnIndex)
    {
        public IReadOnlyList<BulkUpdateRule>? AllRules { get; init; }
    }

    private sealed record DynamicTarget(
        string ConnectionKind,
        string SchemaName,
        string TableName,
        string KeyColumn,
        string UpdateColumn);

    private sealed record PreparedChange(
        long RowNumber,
        string ConnectionKind,
        string SchemaName,
        string TableName,
        string KeyColumn,
        string KeyValueAfter,
        string UpdateColumn,
        string MatchValue,
        string OldValue,
        string NewValue);

    private sealed record ChangeRow(
        long Id,
        string ProfileId,
        string ConnectionKind,
        string SchemaName,
        string TableName,
        string KeyColumn,
        string KeyValueAfter,
        string UpdateColumn,
        string OldValue,
        string NewValue);

    private sealed record ReportRow(
        string ProfileId,
        long RowNumber,
        string MatchValue,
        string? OldValue,
        string NewValue,
        string Status,
        DateTimeOffset ProcessDate,
        string Actor,
        string Remarks,
        string? ErrorMessage);
}

internal sealed record BulkUpdateRule
{
    public long Id { get; init; }
    public required string UpdateTypeId { get; init; }
    public required string MatchType { get; init; }
    public required string MatchLabel { get; init; }
    public required string TargetConnectionKind { get; init; }
    public required string TargetSchema { get; init; }
    public required string TargetTable { get; init; }
    public required string MatchColumn { get; init; }
    public required string UpdateColumn { get; init; }
    public required string TargetKeyColumn { get; init; }
    public required string ValidationRule { get; init; }
    public bool AllowMultipleMatches { get; init; }
    public string[] InputMatchAliases { get; init; } = [];
    public string[] InputNewValueAliases { get; init; } = [];
    public string[] InputRemarksAliases { get; init; } = [];
    public string? SecondaryConnectionKind { get; init; }
    public string? SecondarySchema { get; init; }
    public string? SecondaryTable { get; init; }
    public string? SecondaryMatchColumn { get; init; }
    public string? SecondaryUpdateColumn { get; init; }
    public string? SecondaryKeyColumn { get; init; }
    public string? SecondaryMatchSource { get; init; }
}
