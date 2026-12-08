using ProductManager.Domain.Common;
using System.ComponentModel.DataAnnotations;

namespace ProductManager.Domain.Entities;

/// <summary>
/// Product entity using .NET 10 features and modern C# syntax
/// </summary>
public class Product : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
    public decimal Price { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(50)]
    public string? Category { get; set; }

    public int Stock { get; set; } = 0;
}