namespace Domain.Entities;

public class Consumer
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string Mobile { get; set; } = null!;
}
