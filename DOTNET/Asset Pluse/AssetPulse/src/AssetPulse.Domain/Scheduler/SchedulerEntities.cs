namespace AssetPulse.Domain.Scheduler;

public class SchedulerExecutionStatus
{
    public long Id { get; set; }
    public string SchedulerName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public double Duration { get; set; }
    public string Status { get; set; } = string.Empty;
    public long RecordsProcessed { get; set; }
    public long RecordsFailed { get; set; }
    public DateTime? NextExecution { get; set; }
    public DateTime? LastExecution { get; set; }
}
