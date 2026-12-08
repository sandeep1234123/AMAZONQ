using Dapper;
using Genus.MDM.ODR.Controller.Model;
using Genus.MDM.ODR.Controller.Services.Contracts;
using Genus.MDM.RCDC.Scheduler.Configs;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.Repository;

public sealed class SyncLogRepository : ISyncLogRepository
{
    private readonly DatabaseConfig _config;

    public SyncLogRepository(DatabaseConfig config)
    {
        _config = config;
    }

    // Use BuildMDMConnection() so pooling=true and connection timeout=60s
    // are applied regardless of the JSON config value.
    private NpgsqlConnection CreateConnection() =>
        new NpgsqlConnection(_config.BuildMDMConnection());

    // ── CREATE PENDING (outbox) ──────────────────────────────────────────────
    // Advisory lock serialises concurrent scheduler instances for daily-quota checks.

    public async Task<long> CreatePendingAsync(
        SyncLogOdr log,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        // Serialise daily quota checks across scheduler instances.
        await connection.ExecuteAsync(new CommandDefinition(
            "SELECT pg_advisory_xact_lock(hashtext('RCDC-DISCONNECT-DAILY'));",
            transaction: transaction,
            cancellationToken: cancellationToken));

        // Claim rows atomically: only status=-1 PLANNING DISCONNECT rows.
        const string claimSql = """
            WITH requested AS (
                SELECT value::bigint AS id
                FROM jsonb_array_elements_text(CAST(@MeterJobIds AS jsonb))
            ), locked AS (
                SELECT j.id
                FROM mdas.meter_rcdc_jobs j
                WHERE j.id IN (SELECT id FROM requested)
                  AND j.jobstatus = -1
                  AND j.bridgetype = 'PLANNING'
                  AND j.payload = 'DISCONNECT'
                ORDER BY j.createddate, j.id
                FOR UPDATE OF j SKIP LOCKED
            ), claimed AS (
                UPDATE mdas.meter_rcdc_jobs j
                SET jobstatus   = 0,
                    jobid       = @JobId,
                    bridgetype  = 'PLANNED',
                    updateddate = NOW()
                FROM locked l
                WHERE j.id = l.id
                RETURNING j.id
            )
            SELECT
                (SELECT COUNT(*)::integer FROM requested) AS RequestedCount,
                (SELECT COUNT(*)::integer FROM claimed)   AS ClaimedCount;
            """;

        var claim = await connection.QuerySingleAsync<ClaimCounts>(
            new CommandDefinition(claimSql, log, transaction,
                cancellationToken: cancellationToken));

        if (claim.RequestedCount == 0 || claim.RequestedCount != claim.ClaimedCount)
            throw new InvalidOperationException(
                "One or more disconnect jobs were already claimed by another scheduler instance.");

        await EnforceDailyLimitsAsync(connection, transaction, cancellationToken);

        const string insertSql = """
            INSERT INTO mdas.synclogs_odr
            (
                job_id, operation, status, meter_count, meter_ids,
                meter_job_ids, request_payload, rule_snapshot,
                created_by, client_id, attempt_count
            )
            VALUES
            (
                @JobId, 'DISCONNECT', 'PENDING', @MeterCount,
                CAST(@MeterIds AS jsonb), CAST(@MeterJobIds AS jsonb),
                CAST(@RequestPayload AS jsonb), CAST(@RuleSnapshot AS jsonb),
                @CreatedBy, @ClientId, 0
            )
            RETURNING id;
            """;

        var id = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(insertSql, log, transaction,
                cancellationToken: cancellationToken));

        await transaction.CommitAsync(cancellationToken);
        return id;
    }

    // ── ENFORCE DAILY LIMITS (inside transaction with advisory lock) ─────────
    // Counts status=0 AND status=2 so retrying jobs still consume quota.

    private static async Task EnforceDailyLimitsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string rulesSql = """
            SELECT LOWER(TRIM(rule_type)) AS RuleType,
                   NULLIF(TRIM(payload_text), '') AS PayloadText,
                   COALESCE(payload_value, 0) AS PayloadValue
            FROM mta.disconnect_rules
            WHERE is_active = TRUE
              AND LOWER(TRIM(rule_type)) IN
                  ('total limit/day', 'total limit/day/user', 'total limit/day/client')
            ORDER BY rule_priority, id;
            """;

        var rules = (await connection.QueryAsync<DailyLimitRule>(
            new CommandDefinition(rulesSql, transaction: transaction,
                cancellationToken: cancellationToken))).ToList();

        foreach (var rule in rules)
        {
            if (rule.RuleType == "total limit/day")
            {
                const string countSql = """
                    SELECT COUNT(*)::integer
                    FROM mdas.meter_rcdc_jobs
                    WHERE payload = 'DISCONNECT'
                      AND jobstatus IN (0, 2)
                      AND createddate >= CURRENT_DATE
                      AND createddate <  CURRENT_DATE + INTERVAL '1 day';
                    """;
                var count = await connection.ExecuteScalarAsync<int>(
                    new CommandDefinition(countSql, transaction: transaction,
                        cancellationToken: cancellationToken));
                if (count > rule.PayloadValue)
                    throw new InvalidOperationException(
                        $"Total daily disconnect quota exceeded ({count}/{rule.PayloadValue}).");
            }
            else if (rule.RuleType == "total limit/day/user")
            {
                const string overLimitSql = """
                    SELECT EXISTS (
                        SELECT 1 FROM mdas.meter_rcdc_jobs
                        WHERE payload = 'DISCONNECT'
                          AND jobstatus IN (0, 2)
                          AND createdby IS NOT NULL
                          AND createddate >= CURRENT_DATE
                          AND createddate <  CURRENT_DATE + INTERVAL '1 day'
                        GROUP BY createdby HAVING COUNT(*) > @Limit);
                    """;
                var over = await connection.ExecuteScalarAsync<bool>(
                    new CommandDefinition(overLimitSql, new { Limit = rule.PayloadValue },
                        transaction, cancellationToken: cancellationToken));
                if (over)
                    throw new InvalidOperationException(
                        $"Per-user daily disconnect quota exceeded ({rule.PayloadValue}).");
            }
            else if (rule.RuleType == "total limit/day/client" && rule.PayloadValue > 0)
            {
                const string overLimitSql = """
                    SELECT EXISTS (
                        SELECT 1 FROM mdas.meter_rcdc_jobs
                        WHERE payload = 'DISCONNECT'
                          AND jobstatus IN (0, 2)
                          AND createddate >= CURRENT_DATE
                          AND createddate <  CURRENT_DATE + INTERVAL '1 day'
                          AND clientid IS NOT NULL
                          AND (@ClientId IS NULL OR clientid = @ClientId)
                        GROUP BY clientid HAVING COUNT(*) > @Limit);
                    """;
                var over = await connection.ExecuteScalarAsync<bool>(
                    new CommandDefinition(overLimitSql,
                        new { Limit = rule.PayloadValue, ClientId = rule.PayloadText },
                        transaction, cancellationToken: cancellationToken));
                if (over)
                    throw new InvalidOperationException(
                        $"Per-client daily disconnect quota exceeded ({rule.PayloadValue}).");
            }
        }
    }

    // ── GET RETRYABLE ────────────────────────────────────────────────────────

    public async Task<List<SyncLogOdr>> GetRetryableAsync(
        int batchSize,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            SELECT
                s.id,
                s.job_id              AS JobId,
                s.operation,
                s.status,
                s.meter_count         AS MeterCount,
                s.meter_ids::text     AS MeterIds,
                s.meter_job_ids::text AS MeterJobIds,
                s.request_payload::text AS RequestPayload,
                s.rule_snapshot::text   AS RuleSnapshot,
                s.created_by          AS CreatedBy,
                s.client_id           AS ClientId,
                s.attempt_count       AS AttemptCount,
                s.last_attempt_date   AS LastAttemptDate,
                s.next_retry_date     AS NextRetryDate,
                s.error_message       AS ErrorMessage,
                s.created_date        AS CreatedDate,
                s.updated_date        AS UpdatedDate,
                s.sent_date           AS SentDate
            FROM mdas.synclogs_odr s
            WHERE s.operation = 'DISCONNECT'
              AND s.status     = 'RETRY'
              AND s.next_retry_date <= NOW()
            ORDER BY s.next_retry_date, s.id
            LIMIT @BatchSize;
            """;

        var rows = await connection.QueryAsync<SyncLogOdr>(
            new CommandDefinition(sql, new { BatchSize = batchSize },
                cancellationToken: cancellationToken));

        return rows.ToList();
    }

    // ── MARK SENT ────────────────────────────────────────────────────────────

    public async Task MarkSentAsync(long[] ids , string jobId, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = @"
            UPDATE mdas.mdas_rcdc_jobs
            SET jobid = @JobId,
                createddate    = NOW(),
                updateddate = NOW(),
                bridgetype = 'PLANNED',
                attemptcount = COALESCE(attemptcount, 0) + 1
            WHERE id = any(@Ids);
            ";

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { JobId = jobId, Ids = ids },
                cancellationToken: cancellationToken));
    }

    // ── MARK FAILED (→ RETRY with 5-minute back-off) ─────────────────────────

    public async Task MarkFailedAsync(
        string jobId,
        string error,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            UPDATE mdas.synclogs_odr
            SET status            = 'RETRY',
                attempt_count     = COALESCE(attempt_count, 0) + 1,
                last_attempt_date = NOW(),
                next_retry_date   = NOW() + INTERVAL '5 minutes',
                error_message     = @Error,
                updated_date      = NOW()
            WHERE job_id = @JobId;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { JobId = jobId, Error = error },
                cancellationToken: cancellationToken));
    }


    public async Task MarkRejectedAsync(
        long[] ids,
        string reason,
        CancellationToken cancellationToken)
    {
        if(ids.Count() == 0) return;

        await using var connection = CreateConnection();

        const string sql = """
            UPDATE mdas.meter_rcdc_jobs
            SET jobstatus   = 3,
                updateddate = NOW(),
                remarks     = @Reason,
                bridgetype  = 'REJECTED',
                enddate     = NOW()
            WHERE id = ANY(@Ids);
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Ids = ids, Reason = reason },
                cancellationToken: cancellationToken));
    }

    // ── MARK DEAD ────────────────────────────────────────────────────────────

    public async Task MarkDeadAsync(
        string jobId,
        string error,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            UPDATE mdas.synclogs_odr
            SET status        = 'DEAD',
                error_message = @Error,
                updated_date  = NOW()
            WHERE job_id = @JobId;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(sql, new { JobId = jobId, Error = error },
                cancellationToken: cancellationToken));
    }

    // ── Internal DTOs ────────────────────────────────────────────────────────

    public sealed class DailyLimitRule
    {
        public string RuleType     { get; set; } = string.Empty;
        public string? PayloadText { get; set; }
        public decimal PayloadValue { get; set; }
    }

    public sealed class ClaimCounts
    {
        public int RequestedCount { get; set; }
        public int ClaimedCount   { get; set; }
    }
}
