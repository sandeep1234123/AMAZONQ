namespace GenusPulse.Application.MeterInstallation.DTOs;

// ── Search ───────────────────────────────────────────────────
public record MiSearchRequest(
    string?   MeterNo,
    string?   ConsumerNo,
    string?   Search,
    string[]? InstallTypes,
    DateTime? DateFrom,
    DateTime? DateTo,
    string?   SyncStatus,
    string?   Zone,
    string?   Circle,
    string?   Division,
    string?   SubDivision,
    string?   Substation,
    string?   Lifecycle,
    int       Page     = 1,
    int       PageSize = 25
);

public record MiRowDto(
    string       Id,
    string       MeterNo,
    string       InstallType,
    string       ConsumerName,
    string       ConsumerNo,
    string       DtCode,
    string       DtName,
    HierarchyDto Hierarchy,
    DateTime     InstalledOn,
    string       LifecycleStage,
    string       OverallSyncStatus,
    string       LastEvent
);

public record HierarchyDto(
    string Zone,
    string Circle,
    string Division,
    string SubDivision,
    string Substation
);

// ── Detail ───────────────────────────────────────────────────
public record MiDetailDto(
    string       Id,
    string       MeterNo,
    string       InstallType,
    string       ConsumerName,
    string       ConsumerNo,
    string       DtCode,
    string       DtName,
    HierarchyDto Hierarchy,
    DateTime     InstalledOn,
    string       LifecycleStage,
    string       OverallSyncStatus,
    string       LastEvent,
    string?      SupersededById,
    UpdateInfoDto UpdateInfo
);

public record UpdateInfoDto(
    string    CreatedBy,
    string?   ApprovedBy,
    string    SourceChannel,
    DateTime  CreatedOn,
    DateTime? LastModifiedOn
);

// ── Sync Matrix ──────────────────────────────────────────────
public record SyncCellDto(
    string    TargetSystem,
    string    Operation,
    string    Status,
    string?   FailureReason,
    int       RetryCount,
    int       RetryLimit,
    DateTime? LastAttempt
);

public record SyncMatrixDto(
    string                  RecordId,
    IEnumerable<SyncCellDto> Cells
);

// ── Payload ──────────────────────────────────────────────────
public record PayloadDto(
    string    TargetSystem,
    string    Operation,
    string    Status,
    string?   RequestPayload,
    string?   ResponsePayload,
    int?      HttpStatus,
    double?   LatencyMs,
    DateTime? LastAttempt,
    string?   FailureReason,
    int       RetryCount,
    int       RetryLimit
);

// ── Retry ────────────────────────────────────────────────────
public record RetryResultDto(
    string RetryLogId,
    string Status,
    string Message
);

// ── Dashboard ────────────────────────────────────────────────
public record DashboardSummaryDto(
    long TotalInstallations,
    long InventoryCount,
    long InstalledCount,
    long ReplacedCount,
    long SyncedCount,
    long PendingCount,
    long FailedCount
);

// ── Hierarchy ────────────────────────────────────────────────
public record HierarchyNodeDto(string Value, string Label);

public record MeterTrackerStatusCountDto(
    int DisplayOrder,
    string StatusName,
    long TotalCount
);

public record MeterTrackerInstallationTypeCountDto(
    string InstallType,
    long TotalCount
);

public record MeterTrackerHierarchyDto(
    string? L1,
    string? L1Name,
    string? L2,
    string? L2Name,
    string? L3,
    string? L3Name,
    string? L4,
    string? L4Name,
    string? L5,
    string? L5Name
);

public record MeterTrackerRowDto(
    string Id,
    string MeterNo,
    string? ConsumerNo,
    string? ConsumerName,
    string? InstallType,
    string MeterStatus,
    string DataSource,
    DateTime? ActionDate,
    MeterTrackerHierarchyDto Hierarchy,
    string? SubstationCode,
    string? SubstationName,
    string? FeederCode,
    string? FeederName,
    string? DtCode,
    string? DtName,
    DateTime? SyncDate,
    string? SyncRemarks
);

public record MeterTrackerSearchRequest(
    string? MeterNo,
    string? ConsumerNo,
    string? Search,
    string[]? InstallTypes,
    DateTime? DateFrom,
    DateTime? DateTo,
    string? Status,
    string? L1,
    string? L2,
    string? L3,
    string? L4,
    string? L5,
    int Page = 1,
    int PageSize = 25
);
