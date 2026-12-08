namespace SagaOrchestrator.Entity;

public class SagaLog
{
    public int Id { get; set; }
    public Guid SagaId { get; set; }
    public string Event { get; set; } = string.Empty;
    public string? Message { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
