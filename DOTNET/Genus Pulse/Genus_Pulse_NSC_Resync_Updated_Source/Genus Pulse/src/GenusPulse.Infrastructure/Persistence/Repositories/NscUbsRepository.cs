
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.NscUbsRepush;
using Dapper;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

public sealed class NscUbsRepository(
    DatabaseConnectionFactory connectionFactory)
    : BaseRepository(connectionFactory), INscUbsRepository
{
    private const string SearchConsumerSql = @"
        SELECT
            mtrno,
            consumno,
            ubssyncremarks,
            ubssyncrequired,
            ubssyncdate
        FROM public.meterinstallation
        WHERE consumno::text = ANY(@Values)
        ORDER BY consumno, mtrno";

    private const string SearchMeterSql = @"
        SELECT
            mtrno,
            consumno,
            ubssyncremarks,
            ubssyncrequired,
            ubssyncdate
        FROM public.meterinstallation
        WHERE mtrno::text = ANY(@Values)
        ORDER BY mtrno";

    public async Task<IReadOnlyList<NscUbsRowDto>> SearchAsync(
        string[] values,
        NscUbsSearchType searchType,
        CancellationToken cancellationToken)
    {
        await using var conn =
            (NpgsqlConnection)CreateConnection();

        await conn.OpenAsync(cancellationToken);

        var sql = searchType == NscUbsSearchType.CONSUMER
            ? SearchConsumerSql
            : SearchMeterSql;

        var rows = await conn.QueryAsync<NscUbsRowDto>(
            new CommandDefinition(
                sql,
                new { Values = values },
                cancellationToken: cancellationToken));

        return rows.AsList();
    }

    public async Task<NscUbsRepushResultDto> RepushAsync(
        string[] values,
        NscUbsSearchType searchType,
        string requestedBy,
        CancellationToken cancellationToken)
    {
        await using var conn =
            (NpgsqlConnection)CreateConnection();

        await conn.OpenAsync(cancellationToken);

        await using var tx =
            await conn.BeginTransactionAsync(cancellationToken);

        var requestId = Guid.NewGuid();

        try
        {
            // Lock and capture matching records before changing them.
            var matchSql =
                searchType == NscUbsSearchType.CONSUMER
                    ? SearchConsumerSql + " FOR UPDATE"
                    : SearchMeterSql + " FOR UPDATE";

            var before = (await conn.QueryAsync<NscUbsRowDto>(
                new CommandDefinition(
                    matchSql,
                    new { Values = values },
                    tx,
                    cancellationToken: cancellationToken)))
                .AsList();

            // Update only records found by the selected search type.
            var updateSql =
                searchType == NscUbsSearchType.CONSUMER
                    ? @"
                    UPDATE public.meterinstallation
                    SET ubssyncremarks = NULL,
                        ubssyncrequired = TRUE,
                        ubssyncdate = NULL
                    WHERE consumno::text = ANY(@Values)
                    RETURNING mtrno, consumno;"
                    : @"
                    UPDATE public.meterinstallation
                    SET ubssyncremarks = NULL,
                        ubssyncrequired = TRUE,
                        ubssyncdate = NULL
                    WHERE mtrno::text = ANY(@Values)
                    RETURNING mtrno, consumno;";

            var updated = (await conn.QueryAsync(
                new CommandDefinition(
                    updateSql,
                    new { Values = values },
                    tx,
                    cancellationToken: cancellationToken)))
                .AsList();

            const string auditSql = @"
                INSERT INTO assetpulse.nsc_ubs_repush_audit
                (
                    request_id,
                    consumno,
                    mtrno,
                    search_type,
                    action_type,
                    old_ubssyncremarks,
                    old_ubssyncrequired,
                    old_ubssyncdate,
                    new_ubssyncremarks,
                    new_ubssyncrequired,
                    new_ubssyncdate,
                    status,
                    requested_by
                )
                VALUES
                (
                    @RequestId,
                    @Consumno,
                    @Mtrno,
                    @SearchType,
                    'UBS_REPUSH',
                    @OldRemarks,
                    @OldRequired,
                    @OldDate,
                    NULL,
                    TRUE,
                    NULL,
                    'SUCCESS',
                    @RequestedBy
                );";

            foreach (var row in before)
            {
                await conn.ExecuteAsync(
                    new CommandDefinition(
                        auditSql,
                        new
                        {
                            RequestId = requestId,
                            row.Consumno,
                            row.Mtrno,
                            SearchType = searchType.ToString(),
                            OldRemarks = row.UbsSyncRemarks,
                            OldRequired = row.UbsSyncRequired,
                            OldDate = row.UbsSyncDate,
                            RequestedBy = requestedBy
                        },
                        tx,
                        cancellationToken: cancellationToken));
            }

            await tx.CommitAsync(cancellationToken);

            return new NscUbsRepushResultDto
            {
                RequestId = requestId,
                TotalRequested = values.Length,
                TotalFound = before.Count,
                TotalUpdated = updated.Count,
                UpdatedMeterNumbers = updated
                    .Select(x => (string?)x.mtrno)
                    .Where(x => x != null)
                    .Select(x => x!)
                    .Distinct()
                    .ToArray()
            };
        }

        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);

            // Persist failure audit outside the rolled-back transaction.
            const string failureSql = @"
        INSERT INTO assetpulse.nsc_ubs_repush_audit
        (
            request_id,
            consumno,
            mtrno,
            search_type,
            action_type,
            status,
            requested_by,
            error_message
        )
        VALUES
        (
            @RequestId,
            @Consumno,
            @Mtrno,
            @SearchType,
            'UBS_REPUSH',
            'FAILED',
            @RequestedBy,
            @ErrorMessage
        );";

            foreach (var value in values)
            {
                try
                {
                    await conn.ExecuteAsync(
                        failureSql,
                        new
                        {
                            RequestId = requestId,
                            Consumno = searchType ==
                                NscUbsSearchType.CONSUMER
                                    ? value : null,
                            Mtrno = searchType ==
                                NscUbsSearchType.METER
                                    ? value : null,
                            SearchType = searchType.ToString(),
                            RequestedBy = requestedBy,
                            ErrorMessage = ex.Message
                        });
                }
                catch
                {
                    // Preserve the original database exception.
                }
            }

            throw;
        }

    }
}
