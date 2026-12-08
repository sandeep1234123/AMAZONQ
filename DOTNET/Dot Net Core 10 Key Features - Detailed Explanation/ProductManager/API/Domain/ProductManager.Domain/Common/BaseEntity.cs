namespace ProductManager.Domain.Common;

/// <summary>
/// Base entity class with common properties using .NET 10 features
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}