namespace ProductManager.Application.DTOs;

/// <summary>
/// Product DTOs using record types for immutability (.NET 10 feature)
/// </summary>
public record ProductDto(
    int Id,
    string Name,
    decimal Price,
    string? Description,
    bool IsActive,
    string? Category,
    int Stock,
    DateTime CreatedAt,
    DateTime? UpdatedAt
);

public record CreateProductDto(
    string Name,
    decimal Price,
    string? Description = null,
    string? Category = null,
    int Stock = 0
);

public record UpdateProductDto(
    string? Name = null,
    decimal? Price = null,
    string? Description = null,
    bool? IsActive = null,
    string? Category = null,
    int? Stock = null
);

public record ProductQueryDto(
    int Page = 1,
    int PageSize = 10,
    string? Search = null,
    string? Category = null,
    bool? IsActive = null,
    string? SortBy = "Name",
    bool Ascending = true
);