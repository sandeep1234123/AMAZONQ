using Dapper;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.Reports;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace GenusPulse.Infrastructure.Persistence;

public sealed class ConsumerSyncScheduleRepository(
    DatabaseProfileCatalog profileCatalog,
    DatabaseConnectionFactory connectionFactory,
    ILogger<ConsumerSyncScheduleRepository> logger)
    : IConsumerSyncScheduleRepository
{
    public async Task<ConsumerSyncScheduleConfig?> GetAsync(
        string profileId,
        CancellationToken cancellationToken) =>
        await GetAsync(profileId, cancellationToken, connectionTimeoutSeconds: null);

    private async Task<ConsumerSyncScheduleConfig?> GetAsync(
        string profileId,
        CancellationToken cancellationToken,
        int? connectionTimeoutSeconds)
    {
        var connectionString = profileCatalog.GetConnectionString(profileId, "Default");
        if (connectionTimeoutSeconds.HasValue)
        {
            connectionString = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Timeout = connectionTimeoutSeconds.Value
            }.ConnectionString;
        }

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        if (!await HasScheduleTableAsync(connection, cancellationToken))
            return null;

        return await ReadScheduleAsync(connection, profileId, cancellationToken);
    }

    public async Task<IReadOnlyList<ConsumerSyncScheduleConfig>> GetEnabledSchedulesAsync(
        CancellationToken cancellationToken)
    {
        var schedules = new List<ConsumerSyncScheduleConfig>();

        foreach (var profile in profileCatalog.GetProfiles().Where(profile => profile.IsConfigured))
        {
            try
            {
                var schedule = await GetAsync(
                    profile.Id,
                    cancellationToken,
                    connectionTimeoutSeconds: 5);
                if (schedule is { Enabled: true })
                    schedules.Add(schedule);
            }
            catch (NpgsqlException exception)
            {
                logger.LogWarning(
                    exception,
                    "Could not load the consumer sync schedule for database profile {ProfileId}.",
                    profile.Id);
            }
        }

        return schedules;
    }

    public async Task<ConsumerSyncScheduleConfig?> SaveAsync(
        string profileId,
        ConsumerSyncScheduleRequest request,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateForProfile(profileId, "Default");
        await connection.OpenAsync(cancellationToken);

        await connection.ExecuteAsync(new CommandDefinition(
            @"
            INSERT INTO assetpulse.consumer_sync_schedule
                (profile_id, enabled, schedule_type, schedule_interval, interval_unit,
                 monthly_day, run_at_local_time, time_zone_id, actor_user_id, updated_at_utc)
            VALUES
                (@ProfileId, @Enabled, @ScheduleType, @ScheduleInterval, @IntervalUnit,
                 @MonthlyDay, @RunAtLocalTime, @TimeZoneId, @ActorUserId, NOW())
            ON CONFLICT (profile_id) DO UPDATE
            SET enabled = EXCLUDED.enabled,
                schedule_type = EXCLUDED.schedule_type,
                schedule_interval = EXCLUDED.schedule_interval,
                interval_unit = EXCLUDED.interval_unit,
                monthly_day = EXCLUDED.monthly_day,
                run_at_local_time = EXCLUDED.run_at_local_time,
                time_zone_id = EXCLUDED.time_zone_id,
                actor_user_id = EXCLUDED.actor_user_id,
                updated_at_utc = NOW()",
            new
            {
                ProfileId = profileId,
                request.Enabled,
                request.ScheduleType,
                request.ScheduleInterval,
                request.IntervalUnit,
                request.MonthlyDay,
                request.RunAtLocalTime,
                request.TimeZoneId,
                ActorUserId = actorUserId
            },
            cancellationToken: cancellationToken));

        return await ReadScheduleAsync(connection, profileId, cancellationToken);
    }

    public async Task RecordRunAsync(
        string profileId,
        DateTime runAtUtc,
        string status,
        int addedCount,
        int alreadyPresentCount,
        int failedCount,
        string? error,
        CancellationToken cancellationToken)
    {
        await using var connection = connectionFactory.CreateForProfile(profileId, "Default");
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(new CommandDefinition(
            @"
            UPDATE assetpulse.consumer_sync_schedule
            SET last_run_at_utc = @RunAtUtc,
                last_run_status = @Status,
                last_added_count = @AddedCount,
                last_already_present_count = @AlreadyPresentCount,
                last_failed_count = @FailedCount,
                last_error = @Error
            WHERE profile_id = @ProfileId",
            new
            {
                ProfileId = profileId,
                RunAtUtc = runAtUtc,
                Status = status,
                AddedCount = addedCount,
                AlreadyPresentCount = alreadyPresentCount,
                FailedCount = failedCount,
                Error = error
            },
            cancellationToken: cancellationToken));
    }

    private static async Task<bool> HasScheduleTableAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken) =>
        await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT to_regclass('assetpulse.consumer_sync_schedule') IS NOT NULL",
            cancellationToken: cancellationToken));

    private static Task<ConsumerSyncScheduleConfig?> ReadScheduleAsync(
        NpgsqlConnection connection,
        string profileId,
        CancellationToken cancellationToken) =>
        connection.QuerySingleOrDefaultAsync<ConsumerSyncScheduleConfig>(
            new CommandDefinition(
                SelectScheduleSql,
                new { ProfileId = profileId },
                cancellationToken: cancellationToken));

    private const string SelectScheduleSql = @"
        SELECT
            profile_id AS ""ProfileId"",
            enabled AS ""Enabled"",
            schedule_type AS ""ScheduleType"",
            schedule_interval AS ""ScheduleInterval"",
            interval_unit AS ""IntervalUnit"",
            monthly_day AS ""MonthlyDay"",
            run_at_local_time AS ""RunAtLocalTime"",
            time_zone_id AS ""TimeZoneId"",
            actor_user_id AS ""ActorUserId"",
            last_run_at_utc AS ""LastRunAtUtc"",
            last_run_status AS ""LastRunStatus"",
            last_added_count AS ""LastAddedCount"",
            last_already_present_count AS ""LastAlreadyPresentCount"",
            last_failed_count AS ""LastFailedCount"",
            last_error AS ""LastError""
        FROM assetpulse.consumer_sync_schedule
        WHERE profile_id = @ProfileId";
}
