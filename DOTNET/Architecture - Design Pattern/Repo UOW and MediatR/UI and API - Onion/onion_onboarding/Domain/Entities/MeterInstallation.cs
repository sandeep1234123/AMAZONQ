namespace Domain.Entities;

public class MeterInstallation
{
    public Guid Id { get; set; }
    public Guid MeterId { get; set; }
    public Guid ConsumerId { get; set; }
    public DateTime InstalledOn { get; set; }
    
    public Meter? Meter { get; set; }
    public Consumer? Consumer { get; set; }
}
