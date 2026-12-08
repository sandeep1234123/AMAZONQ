namespace AssetPulse.Domain.MeterInstallation;

public class MeterInstallation
{
    public string Id { get; set; } = string.Empty;
    public string MeterNo { get; set; } = string.Empty;
    public string InstallType { get; set; } = string.Empty;
    public string ConsumerName { get; set; } = string.Empty;
    public string ConsumerNo { get; set; } = string.Empty;
    public string DtCode { get; set; } = string.Empty;
    public string DtName { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Circle { get; set; } = string.Empty;
    public string Division { get; set; } = string.Empty;
    public string SubDivision { get; set; } = string.Empty;
    public string Substation { get; set; } = string.Empty;
    public DateTime InstalledOn { get; set; }
    public string LifecycleStage { get; set; } = string.Empty;
    public string OverallSyncStatus { get; set; } = string.Empty;
    public string LastEvent { get; set; } = string.Empty;
    public string? SupersededById { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public string? ApprovedBy { get; set; }
    public string SourceChannel { get; set; } = string.Empty;
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
    public DateTime? LastModifiedOn { get; set; }
}

public class CommunicationLog
{
    public string Id { get; set; } = string.Empty;
    public string MeterInstallationId { get; set; } = string.Empty;
    public string TargetSystem { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public int RetryCount { get; set; }
    public int RetryLimit { get; set; } = 3;
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }
    public int? HttpStatus { get; set; }
    public double? LatencyMs { get; set; }
    public DateTime? LastAttempt { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}

public class RetryLog
{
    public string Id { get; set; } = string.Empty;
    public string CommunicationLogId { get; set; } = string.Empty;
    public string MeterInstallationId { get; set; } = string.Empty;
    public string TargetSystem { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string RetriedBy { get; set; } = string.Empty;
    public DateTime RetriedOn { get; set; } = DateTime.UtcNow;
    public string ResultStatus { get; set; } = string.Empty;
}
