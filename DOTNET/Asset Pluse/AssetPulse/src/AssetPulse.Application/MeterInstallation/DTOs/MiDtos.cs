namespace AssetPulse.Application.MeterInstallation.DTOs;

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
