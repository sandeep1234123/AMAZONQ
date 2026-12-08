namespace GenusPulse.Application.Reports;

public sealed record ConsumerSyncScheduleConfig(
    string ProfileId,
    bool Enabled,
    string ScheduleType,
    int ScheduleInterval,
    string IntervalUnit,
    int MonthlyDay,
    string RunAtLocalTime,
    string TimeZoneId,
    long ActorUserId,
    DateTime? LastRunAtUtc,
    string? LastRunStatus,
    int LastAddedCount,
    int LastAlreadyPresentCount,
    int LastFailedCount,
    string? LastError);

public sealed record ConsumerSyncScheduleRequest(
    bool Enabled,
    string ScheduleType,
    int ScheduleInterval,
    string IntervalUnit,
    int MonthlyDay,
    string RunAtLocalTime,
    string TimeZoneId);

public sealed record ConsumerSyncScheduleStatus(
    bool Enabled,
    string ScheduleType,
    int ScheduleInterval,
    string IntervalUnit,
    int MonthlyDay,
    string RunAtLocalTime,
    string TimeZoneId,
    DateTime? LastRunAtUtc,
    string? LastRunStatus,
    int LastAddedCount,
    int LastAlreadyPresentCount,
    int LastFailedCount,
    string? LastError);
