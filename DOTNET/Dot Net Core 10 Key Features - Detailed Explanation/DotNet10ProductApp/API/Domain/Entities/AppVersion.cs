namespace ProductApp.Domain.Entities;

public class AppVersion
{
    public int Id { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? ReleaseNotes { get; set; }
    public bool IsActive { get; set; } = true;
}