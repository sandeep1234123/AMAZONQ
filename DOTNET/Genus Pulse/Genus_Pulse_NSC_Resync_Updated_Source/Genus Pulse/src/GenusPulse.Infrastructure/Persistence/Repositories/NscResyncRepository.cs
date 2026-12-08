using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.NscResync;
using Dapper;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence.Repositories;

public sealed class NscResyncRepository(DatabaseConnectionFactory connectionFactory) : BaseRepository(connectionFactory), INscResyncRepository
{
    public async Task<IReadOnlyList<NscResyncRowDto>> SearchAsync(string[] applicationIds, CancellationToken cancellationToken)
    {
        await using var conn = (NpgsqlConnection)CreateConnection();
        await conn.OpenAsync(cancellationToken);
        const string sql = @"
                          SELECT
                              applicationid,
                              syncrequired,
                              syncremarks,
                              syncdate,
                              syncattemptcount
                          FROM public.newserviceconnection
                          WHERE applicationid = ANY(@ApplicationIds);";
        var rows = await conn.QueryAsync<NscResyncRowDto>(new CommandDefinition(sql,
            new { ApplicationIds = applicationIds }, cancellationToken: cancellationToken));
        return rows.AsList();
    }

    public async Task<NscRepushResultDto> RepushAsync(string[] applicationIds, string requestedBy, CancellationToken cancellationToken)
    {
        await using var conn = (NpgsqlConnection)CreateConnection();
        await conn.OpenAsync(cancellationToken);
        await using var tx = await conn.BeginTransactionAsync(cancellationToken);
        try
        {
            const string updateSql = @"
                UPDATE public.newserviceconnection
                SET syncrequired = TRUE,
                    syncremarks = NULL,
                    syncdate = NULL,
                    syncattemptcount = 0
                WHERE applicationid = ANY(@ApplicationIds)
                RETURNING applicationid";
            var updated = (await conn.QueryAsync<string>(new CommandDefinition(updateSql,
                new { ApplicationIds = applicationIds }, tx, cancellationToken: cancellationToken))).AsList();

            if (updated.Count > 0)
            {
                const string auditSql = @"
                    INSERT INTO assetpulse.nsc_wfm_resync_audit (applicationid, requested_by, requested_on)
                    VALUES (@ApplicationId, @RequestedBy, NOW())";
                foreach (var id in updated)
                    await conn.ExecuteAsync(new CommandDefinition(auditSql,
                        new { ApplicationId = id, RequestedBy = requestedBy }, tx, cancellationToken: cancellationToken));
            }

            await tx.CommitAsync(cancellationToken);
            return new NscRepushResultDto
            {
                TotalRequested = applicationIds.Length,
                TotalUpdated = updated.Count,
                UpdatedApplicationIds = updated
            };
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
