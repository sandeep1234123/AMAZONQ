namespace AssetPulse.Domain.Audit;

public class AuditLog
{
    public long Id { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string ApiName { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? RequestJson { get; set; }
    public string? ResponseJson { get; set; }
    public string Status { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}

public class ErrorLog
{
    public long Id { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string ApiName { get; set; } = string.Empty;
    public string Exception { get; set; } = string.Empty;
    public string? StackTrace { get; set; }
    public string Severity { get; set; } = "Error";
    public DateTime OccurredOn { get; set; } = DateTime.UtcNow;
}
