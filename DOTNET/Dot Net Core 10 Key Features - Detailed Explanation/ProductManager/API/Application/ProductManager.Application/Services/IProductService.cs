using ProductManager.Application.Common;
using ProductManager.Application.DTOs;

namespace ProductManager.Application.Services;

/// <summary>
/// Product service interface using modern async patterns
/// </summary>
public interface IProductService
{
    Task<ApiResponse<ProductDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<PagedResult<ProductDto>>> GetAllAsync(ProductQueryDto query, CancellationToken cancellationToken = default);
    Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto createDto, CancellationToken cancellationToken = default);
    Task<ApiResponse<ProductDto>> UpdateAsync(int id, UpdateProductDto updateDto, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResponse<bool>> ExistsAsync(int id, CancellationToken cancellationToken = default);
}