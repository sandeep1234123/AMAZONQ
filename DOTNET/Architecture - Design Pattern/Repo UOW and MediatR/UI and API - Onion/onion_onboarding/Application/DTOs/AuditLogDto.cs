namespace Application.DTOs;

public class AuditLogDto
{
    public Guid Id { get; set; }
    public string TableName { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public DateTime Timestamp { get; set; }
    public string? Details { get; set; }
}
