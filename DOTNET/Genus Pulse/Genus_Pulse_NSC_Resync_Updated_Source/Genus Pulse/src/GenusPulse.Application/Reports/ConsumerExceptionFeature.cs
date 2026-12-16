namespace GenusPulse.Application.Reports;

public sealed record ConsumerExceptionMissingDto(
    string ConsumerNumber,
    string? ConsumerName,
    string? MobileNumber,
    string? MeterNo,
    string? InstallType);

public sealed record ConsumerExceptionReportDto(
    long ConsumerPortalCount,
    long ConsumerMasterCount,
    long DifferenceCount,
    IReadOnlyList<ConsumerExceptionMissingDto> MissingConsumers,
    IReadOnlyList<ConsumerExceptionMissingMobileDto> MissingMobileConsumers);

public sealed record ConsumerExceptionMissingMobileDto(
    string ConsumerNumber,
    string? ConsumerName,
    string MobileNumber,
    string? MeterNo,
    string? InstallType);

public sealed record ConsumerSyncResultDto(
    int RequestedCount,
    int AddedCount,
    int AlreadyPresentCount,
    int FailedCount,
    IReadOnlyList<ConsumerSyncFailureDto> Failures);

public sealed record ConsumerSyncFailureDto(
    string ConsumerNumber,
    string Reason);

public sealed record ConsumerMobileSyncResultDto(
    int RequestedCount,
    int UpdatedCount,
    int AlreadyPopulatedCount,
    int FailedCount,
    IReadOnlyList<ConsumerSyncFailureDto> Failures);
