using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Genus.MDM.ODR.Controller.Model;
using Genus.MDM.ODR.Controller.Services.Contracts;
using Genus.MDM.RCDC.Scheduler.Configs;
using Npgsql;

namespace Genus.MDM.ODR.Controller.Repository;

public sealed class DisconnectRuleRepository : IDisconnectRuleRepository
{
    private readonly DatabaseConfig _databaseConfig;

    public DisconnectRuleRepository(DatabaseConfig databaseConfig)
    {
        _databaseConfig = databaseConfig;
    }

    // Use BuildMDMConnection() so pooling=true and connection timeout=60s
    // are applied regardless of the JSON config value.
    private NpgsqlConnection CreateConnection() =>
        new NpgsqlConnection(_databaseConfig.BuildMDMConnection());

    public async Task<List<DisconnectRule>> GetActiveRulesAsync(
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            SELECT
                id,
                rule_type      AS RuleType,
                payload_text   AS PayloadText,
                is_active      AS IsActive,
                created_by     AS CreatedBy,
                created_date   AS CreatedDate,
                payload_date   AS PayloadDate,
                COALESCE(payload_value, 0) AS PayloadValue,
                rule_priority  AS RulePriority
            FROM mta.disconnect_rules
            WHERE is_active = TRUE
            ORDER BY rule_priority, id;
            """;

        var result = await connection.QueryAsync<DisconnectRule>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));

        return result.ToList();
    }

    // Daily limit counts include status=0 (sent) AND status=2 (retrying)
    // so quota is not re-used by retrying jobs.
    public async Task<int> GetTodayUsageAsync(CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            SELECT COUNT(*)::integer
            FROM mdas.meter_rcdc_jobs
            WHERE payload = 'DISCONNECT'
              AND jobstatus IN (0, 2)
              AND createddate >= CURRENT_DATE
              AND createddate <  CURRENT_DATE + INTERVAL '1 day';
            """;

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, cancellationToken: cancellationToken));
    }

    public async Task<int> GetTodayUserUsageAsync(
        string createdBy,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            SELECT COUNT(*)::integer
            FROM mdas.meter_rcdc_jobs
            WHERE payload = 'DISCONNECT'
              AND jobstatus IN (0, 2)
              AND createdby = @CreatedBy
              AND createddate >= CURRENT_DATE
              AND createddate <  CURRENT_DATE + INTERVAL '1 day';
            """;

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { CreatedBy = createdBy },
                cancellationToken: cancellationToken));
    }

    public async Task<int> GetTodayClientUsageAsync(
        string clientId,
        CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();

        const string sql = """
            SELECT COUNT(*)::integer
            FROM mdas.meter_rcdc_jobs
            WHERE payload = 'DISCONNECT'
              AND jobstatus IN (0, 2)
              AND clientid = @ClientId
              AND createddate >= CURRENT_DATE
              AND createddate <  CURRENT_DATE + INTERVAL '1 day';
            """;

        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { ClientId = clientId },
                cancellationToken: cancellationToken));
    }
}
