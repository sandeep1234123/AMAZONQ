namespace AssetPulse.Domain.Dashboard;

public class DashboardSummary
{
    public long Id { get; set; }
    public DateTime DashboardDate { get; set; }
    public long TotalTransactions { get; set; }
    public long SuccessfulTransactions { get; set; }
    public long FailedTransactions { get; set; }
    public long PendingTransactions { get; set; }
    public long RetryTransactions { get; set; }
    public double AverageResponseTime { get; set; }
    public int TotalUtilities { get; set; }
    public int HealthyUtilities { get; set; }
    public int FailedUtilities { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
