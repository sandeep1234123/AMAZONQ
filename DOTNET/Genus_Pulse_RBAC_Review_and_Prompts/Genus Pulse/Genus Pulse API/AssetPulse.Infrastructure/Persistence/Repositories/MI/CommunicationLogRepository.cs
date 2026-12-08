using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Exceptions;
using Dapper;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence.Repositories.MI;

public class CommunicationLogRepository(IConfiguration config)
    : BaseRepository(config), ICommunicationLogRepository
{
    // ── Get all payloads for a MI record ─────────────────────
    public async Task<object?> GetPayloadAsync(string miId, string targetSystem, string operation)
    {
        using var conn = CreateConnection();

        // When targetSystem is empty → return all rows (used by payload viewer)
        if (string.IsNullOrEmpty(targetSystem))
        {
            // TODO: stored procedure sp_get_payload(@MiId) — uncomment when deployed
            // var spRows = await conn.QueryAsync("SELECT * FROM assetpulse.sp_get_payload(@MiId)", new { MiId = miId });
            // return spRows.Cast<object>();

            // Raw SQL fallback
            const string allSql = @"
                SELECT target_system, operation, status,
                       request_payload, response_payload,
                       http_status, latency_ms, last_attempt,
                       failure_reason, retry_count, retry_limit
                FROM assetpulse.communication_log
                WHERE meter_installation_id = @MiId
                ORDER BY target_system, operation";
            var rows = await conn.QueryAsync(allSql, new { MiId = miId });
            return rows.Cast<object>();
        }

        // Single cell lookup
        const string sql = @"
            SELECT target_system, operation, status,
                   request_payload, response_payload,
                   http_status, latency_ms, last_attempt,
                   failure_reason, retry_count, retry_limit
            FROM assetpulse.communication_log
            WHERE meter_installation_id = @MiId
              AND target_system = @TargetSystem
              AND operation     = @Operation";
        return await conn.QueryFirstOrDefaultAsync(sql,
            new { MiId = miId, TargetSystem = targetSystem, Operation = operation });
    }

    // ── Retry via sp_retry_sync stored procedure ─────────────
    public async Task<string> RetrySyncAsync(string miId, string targetSystem, string operation, string retriedBy)
    {
        using var conn = CreateConnection();

        try
        {
            // TODO: stored procedure sp_retry_sync — uncomment when deployed
            // var retryLogId = await conn.ExecuteScalarAsync<string>(
            //     "SELECT assetpulse.sp_retry_sync(@MiId,@TargetSystem,@Operation,@RetriedBy)",
            //     new { MiId = miId, TargetSystem = targetSystem, Operation = operation, RetriedBy = retriedBy });
            // return retryLogId ?? throw new AssetPulseException("Retry procedure returned null.");

            // Raw SQL fallback — manual retry logic
            var cl = await conn.QueryFirstOrDefaultAsync(
                @"SELECT id, retry_count, retry_limit
                  FROM assetpulse.communication_log
                  WHERE meter_installation_id = @MiId
                    AND target_system = @TargetSystem
                    AND operation     = @Operation",
                new { MiId = miId, TargetSystem = targetSystem, Operation = operation })
                ?? throw new NotFoundException("CommunicationLog", $"{miId}/{targetSystem}/{operation}");

            dynamic clRow = cl;
            if ((int)clRow.retry_count >= (int)clRow.retry_limit)
                throw new GenusPulseException("Retry limit exhausted. Please raise a support ticket.");

            await conn.ExecuteAsync(
                @"UPDATE assetpulse.communication_log
                  SET status = 'pending', retry_count = retry_count + 1, last_attempt = NOW()
                  WHERE id = @Id",
                new { Id = (string)clRow.id });

            var retryLogId = "rl_" + Guid.NewGuid().ToString("N");
            await conn.ExecuteAsync(
                @"INSERT INTO assetpulse.retry_log
                    (id, communication_log_id, meter_installation_id, target_system, operation, retried_by, retried_on, result_status)
                  VALUES (@Id, @ClId, @MiId, @TargetSystem, @Operation, @RetriedBy, NOW(), 'pending')",
                new { Id = retryLogId, ClId = (string)clRow.id, MiId = miId, TargetSystem = targetSystem, Operation = operation, RetriedBy = retriedBy });

            // Recompute overall_sync_status
            await conn.ExecuteAsync(
                @"UPDATE assetpulse.meter_installation
                  SET overall_sync_status = (
                      SELECT CASE
                          WHEN EXISTS (SELECT 1 FROM assetpulse.communication_log WHERE meter_installation_id = @MiId AND status = 'failed')  THEN 'failed'
                          WHEN EXISTS (SELECT 1 FROM assetpulse.communication_log WHERE meter_installation_id = @MiId AND status = 'pending') THEN 'pending'
                          ELSE 'synced'
                      END
                  )
                  WHERE id = @MiId",
                new { MiId = miId });

            return retryLogId;
        }
        catch (PostgresException ex) when (ex.Message.Contains("Retry limit exhausted"))
        {
            throw new GenusPulseException("Retry limit exhausted. Please raise a support ticket.");
        }
        catch (PostgresException ex) when (ex.Message.Contains("not found"))
        {
            throw new NotFoundException("CommunicationLog", $"{miId}/{targetSystem}/{operation}");
        }
    }

    // ── Retry history ────────────────────────────────────────
    public async Task<IEnumerable<object>> GetRetryHistoryAsync(string miId)
    {
        using var conn = CreateConnection();
        const string sql = @"
            SELECT id, target_system, operation, retried_by, retried_on, result_status
            FROM assetpulse.retry_log
            WHERE meter_installation_id = @MiId
            ORDER BY retried_on DESC";
        var rows = await conn.QueryAsync(sql, new { MiId = miId });
        return rows.Cast<object>();
    }
}
