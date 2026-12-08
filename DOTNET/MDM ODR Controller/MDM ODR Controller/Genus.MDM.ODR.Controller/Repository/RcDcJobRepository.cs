using Dapper;
using Genus.MDM.ODR.Controller.Model;
using Genus.MDM.ODR.Controller.Services.Contracts;
using Genus.MDM.RCDC.Scheduler.Configs;
using Npgsql;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Repository;

public sealed class RcDcJobRepository : IRcDcJobRepository
{
    private readonly DatabaseConfig _config;

    public RcDcJobRepository(DatabaseConfig config)
    {
        _config = config;
    }

    // Use BuildMDMConnection() on every connection so pooling=true and
    // connection timeout=60s are applied regardless of the JSON config value.
    private NpgsqlConnection CreateConnection() =>
        new NpgsqlConnection(_config.BuildMDMConnection());

    // ── DISCONNECT: status=-1, bridgetype=PLANNING ──────────────────────────

    public async Task<List<PendingRCDCJobModel>> GetPendingDisconnectJobsAsync(
        int batchSize,
        CancellationToken cancellationToken)
    {
        if (batchSize <= 0) batchSize = 2000;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                dc.id,
                meterid,
                payload,
                bridgetype,
                jobstatus,
                createddate,
                createdby,
                clientid,
                COALESCE(attempcount, 0) AS attemptcount,
                startdate,
                enddate,
                mm.official_hierarchy as officehierarchy,
                mm.network_hierarchy as networkhierarchy
            FROM mdas.meter_rcdc_jobs dc join master.meters mm on dc.meterid = mm.meter_id
            WHERE 1= case when jobstatus = -1 AND bridgetype = 'PLANNING'  AND payload = 'DISCONNECT' then 1
              when jobstatus > 1   AND bridgetype = 'PLANNED'  AND payload = 'DISCONNECT' and enddate > now() and attemptcount < 5
            
            LIMIT @BatchSize;
            """;

        var result = await connection.QueryAsync<PendingRCDCJobModel>(
            new CommandDefinition(sql, new { BatchSize = batchSize },
                cancellationToken: cancellationToken, commandTimeout: 1200));

        return result.ToList();
    }

    // ── RECONNECT: status=-1, bridgetype=PLANNING ───────────────────────────

    public async Task<List<PendingRCDCJobModel>> GetPendingReconnectJobsAsync(
        int batchSize,
        CancellationToken cancellationToken)
    {
        if (batchSize <= 0) batchSize = 2000;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                id,
                meterid,
                payload,
                bridgetype,
                jobstatus,
                createddate,
                createdby,
                clientid,
                COALESCE(attempcount, 0) AS attemptcount,
                startdate,
                enddate
            FROM mdas.meter_rcdc_jobs
            WHERE bridgetype = 'PLANNING'
              AND payload = 'RECONNECT'
            LIMIT @BatchSize;
            """;

        var result = await connection.QueryAsync<PendingRCDCJobModel>(
            new CommandDefinition(sql, new { BatchSize = batchSize },
                cancellationToken: cancellationToken, commandTimeout: 1200));

        return result.ToList();
    }

    // ── RETRYABLE DISCONNECT: status=2, within 3-day window ─────────────────

    public async Task<List<PendingRCDCJobModel>> GetRetryableDisconnectJobsAsync(
        int batchSize,
        CancellationToken cancellationToken)
    {
        if (batchSize <= 0) batchSize = 2000;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            SELECT
                id,
                meterid,
                payload,
                bridgetype,
                jobstatus,
                createddate,
                createdby,
                clientid,
                COALESCE(attempcount, 0) AS attemptcount,
                startdate,
                enddate
            FROM mdas.meter_rcdc_jobs
            WHERE jobstatus = 2
              AND payload = 'DISCONNECT'
              AND enddate > NOW()
            ORDER BY createddate, id
            LIMIT @BatchSize;
            """;

        var result = await connection.QueryAsync<PendingRCDCJobModel>(
            new CommandDefinition(sql, new { BatchSize = batchSize },
                cancellationToken: cancellationToken, commandTimeout: 1200));

        return result.ToList();
    }

    // ── INCREMENT ATTEMPT COUNT ──────────────────────────────────────────────

    public async Task IncrementAttemptCountAsync(
        IEnumerable<long> jobIds,
        CancellationToken cancellationToken)
    {
        var ids = jobIds.Distinct().ToArray();
        if (ids.Length == 0) return;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            UPDATE mdas.meter_rcdc_jobs
            SET
                attempcount = COALESCE(attempcount, 0) + 1,
                updateddate = NOW()
            WHERE id = ANY(@Ids);
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Ids = ids },
                cancellationToken: cancellationToken, commandTimeout: 200));
    }

    // ── MARK PLANNED: status=0, bridgetype=PLANNED ──────────────────────────

    public async Task MarkPlannedAsync(
        IEnumerable<long> jobIds,
        string jobId,
        CancellationToken cancellationToken)
    {
        var ids = jobIds.Distinct().ToArray();
        if (ids.Length == 0) return;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            UPDATE mdas.meter_rcdc_jobs
            SET
                jobid       = @JobId,
                bridgetype  = 'PLANNED',
                createddate = now(),
                jobid = @JobId,
                updateddate = NOW(),
                attemptcount = COALESCE(attemptcount, 0) + 1
            WHERE id = ANY(@Ids);
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Ids = ids, JobId = jobId },
                cancellationToken: cancellationToken, commandTimeout: 200));
    }

    // ── MARK FAILED: return to PLANNING (status=-1) ──────────────────────────

    public async Task MarkFailedAsync(
        IEnumerable<long> jobIds,
        CancellationToken cancellationToken)
    {
        var ids = jobIds.Distinct().ToArray();
        if (ids.Length == 0) return;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            UPDATE mdas.meter_rcdc_jobs
            SET
                jobstatus   = -1,
                bridgetype  = 'PLANNING',
                updateddate = NOW()
            WHERE id = ANY(@Ids);
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Ids = ids },
                cancellationToken: cancellationToken, commandTimeout: 200));
    }

    // ── MARK PUBLISH FAILED: status=2, enddate=startdate+3days ──────────────

    public async Task MarkPublishFailedAsync(
        IEnumerable<long> jobIds,
        CancellationToken cancellationToken)
    {
        var ids = jobIds.Distinct().ToArray();
        if (ids.Length == 0) return;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            UPDATE mdas.meter_rcdc_jobs
            SET
                jobstatus   = 2,
                enddate     = COALESCE(startdate, createddate) + INTERVAL '3 days',
                updateddate = NOW()
            WHERE id = ANY(@Ids);
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Ids = ids },
                cancellationToken: cancellationToken, commandTimeout: 200));
    }

    // ── CANCEL DISCONNECT JOBS FOR METER: status=3, enddate=NOW() ───────────

    public async Task<int> CancelDisconnectJobsForMeterAsync(
        string meterId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(meterId)) return 0;

        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            UPDATE mdas.meter_rcdc_jobs
            SET
                jobstatus   = 3,
                enddate     = NOW(),
                updateddate = NOW()
            WHERE meterid   = @MeterId
              AND payload   = 'DISCONNECT'
              AND jobstatus IN (-1, 0, 2)
              AND (enddate IS NULL OR enddate > NOW());
            """;

        return await connection.ExecuteAsync(
            new CommandDefinition(sql, new { MeterId = meterId },
                cancellationToken: cancellationToken, commandTimeout: 200));
    }
}
