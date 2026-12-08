namespace Domain.Entities;

public class Meter
{
    public Guid Id { get; set; }
    public string SerialNumber { get; set; } = null!;
    public string Model { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
