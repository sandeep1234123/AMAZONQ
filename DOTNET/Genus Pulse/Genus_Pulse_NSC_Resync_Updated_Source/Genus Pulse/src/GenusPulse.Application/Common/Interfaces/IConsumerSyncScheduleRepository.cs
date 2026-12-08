using GenusPulse.Application.Reports;

namespace GenusPulse.Application.Common.Interfaces;

public interface IConsumerSyncScheduleRepository
{
    Task<ConsumerSyncScheduleConfig?> GetAsync(
        string profileId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ConsumerSyncScheduleConfig>> GetEnabledSchedulesAsync(
        CancellationToken cancellationToken);

    Task<ConsumerSyncScheduleConfig?> SaveAsync(
        string profileId,
        ConsumerSyncScheduleRequest request,
        long actorUserId,
        CancellationToken cancellationToken);

    Task RecordRunAsync(
        string profileId,
        DateTime runAtUtc,
        string status,
        int addedCount,
        int alreadyPresentCount,
        int failedCount,
        string? error,
        CancellationToken cancellationToken);
}
