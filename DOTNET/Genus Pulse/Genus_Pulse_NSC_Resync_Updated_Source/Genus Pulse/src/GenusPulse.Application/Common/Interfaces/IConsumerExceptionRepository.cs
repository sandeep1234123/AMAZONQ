using GenusPulse.Application.Reports;

namespace GenusPulse.Application.Common.Interfaces;

public interface IConsumerExceptionRepository
{
    Task<ConsumerExceptionReportDto> GetReportAsync(CancellationToken cancellationToken);

    Task<byte[]> ExportMissingConsumersExcelAsync(CancellationToken cancellationToken);

    Task<byte[]> ExportMissingConsumersCsvAsync(CancellationToken cancellationToken);

    Task<ConsumerSyncResultDto> SyncMissingAsync(
        IReadOnlyCollection<string>? consumerNumbers,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<ConsumerMobileSyncResultDto> SyncMissingMobilesAsync(
        IReadOnlyCollection<string>? consumerNumbers,
        long actorUserId,
        CancellationToken cancellationToken);
}
