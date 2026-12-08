namespace AssetPulse.Domain.Reports;

public class McoIntegrationReport
{
    public long Id { get; set; }
    public string RequestId { get; set; } = string.Empty;
    public string ApplicationNo { get; set; } = string.Empty;
    public string MeterNo { get; set; } = string.Empty;
    public string Utility { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RequestTime { get; set; }
    public DateTime? ResponseTime { get; set; }
    public double ExecutionTime { get; set; }
    public int RetryCount { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}

public class NscIntegrationReport
{
    public long Id { get; set; }
    public string ApplicationNo { get; set; } = string.Empty;
    public string ConsumerNo { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string ApprovalStatus { get; set; } = string.Empty;
    public bool SentToUtility { get; set; }
    public bool ReceivedFromUtility { get; set; }
    public int RetryCount { get; set; }
    public double ExecutionTime { get; set; }
    public string? ValidationError { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}

public class InitialMasterSyncReport
{
    public long Id { get; set; }
    public string SyncId { get; set; } = string.Empty;
    public string MeterNo { get; set; } = string.Empty;
    public string Utility { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SyncDate { get; set; }
    public double ExecutionTime { get; set; }
    public int RetryCount { get; set; }
    public string? FailureReason { get; set; }
    public DateTime ProcessedDate { get; set; }
}

public class AttributeChangeReport
{
    public long Id { get; set; }
    public string ChangeId { get; set; } = string.Empty;
    public string MeterNo { get; set; } = string.Empty;
    public string AttributeName { get; set; } = string.Empty;
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string Status { get; set; } = string.Empty;
    public double ExecutionTime { get; set; }
    public string UpdatedBy { get; set; } = string.Empty;
    public DateTime UpdatedDate { get; set; }
}
