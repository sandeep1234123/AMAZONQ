using AutoMapper;
using ProductManager.Application.Common;
using ProductManager.Application.DTOs;
using ProductManager.Domain.Entities;
using ProductManager.Domain.Interfaces;
using System.Linq.Expressions;

namespace ProductManager.Application.Services;

/// <summary>
/// Product service implementation using .NET 10 features
/// </summary>
public class ProductService(IRepository<Product> repository, IMapper mapper) : IProductService
{
    public async Task<ApiResponse<ProductDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await repository.GetByIdAsync(id, cancellationToken);
        
        if (product == null)
            return ApiResponse<ProductDto>.ErrorResult("Product not found");

        var productDto = mapper.Map<ProductDto>(product);
        return ApiResponse<ProductDto>.SuccessResult(productDto);
    }

    public async Task<ApiResponse<PagedResult<ProductDto>>> GetAllAsync(ProductQueryDto query, CancellationToken cancellationToken = default)
    {
        // Build filter expression
        Expression<Func<Product, bool>>? filter = null;
        if (!string.IsNullOrEmpty(query.Search))
        {
            filter = p => p.Name.Contains(query.Search) || 
                         (p.Description != null && p.Description.Contains(query.Search));
        }

        if (!string.IsNullOrEmpty(query.Category))
        {
            var categoryFilter = (Expression<Func<Product, bool>>)(p => p.Category == query.Category);
            filter = filter == null ? categoryFilter : CombineExpressions(filter, categoryFilter);
        }

        if (query.IsActive.HasValue)
        {
            var activeFilter = (Expression<Func<Product, bool>>)(p => p.IsActive == query.IsActive.Value);
            filter = filter == null ? activeFilter : CombineExpressions(filter, activeFilter);
        }

        // Build order expression
        Expression<Func<Product, object>> orderBy = query.SortBy?.ToLower() switch
        {
            "price" => p => p.Price,
            "createdat" => p => p.CreatedAt,
            "category" => p => p.Category ?? string.Empty,
            _ => p => p.Name
        };

        var (products, totalCount) = await repository.GetPagedAsync(
            query.Page, 
            query.PageSize, 
            filter, 
            orderBy, 
            query.Ascending, 
            cancellationToken);

        var productDtos = mapper.Map<IEnumerable<ProductDto>>(products);
        var totalPages = (int)Math.Ceiling((double)totalCount / query.PageSize);

        var pagedResult = new PagedResult<ProductDto>(
            productDtos, 
            totalCount, 
            query.Page, 
            query.PageSize, 
            totalPages);

        return ApiResponse<PagedResult<ProductDto>>.SuccessResult(pagedResult);
    }

    public async Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto createDto, CancellationToken cancellationToken = default)
    {
        var product = mapper.Map<Product>(createDto);
        var createdProduct = await repository.AddAsync(product, cancellationToken);
        var productDto = mapper.Map<ProductDto>(createdProduct);
        
        return ApiResponse<ProductDto>.SuccessResult(productDto, "Product created successfully");
    }

    public async Task<ApiResponse<ProductDto>> UpdateAsync(int id, UpdateProductDto updateDto, CancellationToken cancellationToken = default)
    {
        var existingProduct = await repository.GetByIdAsync(id, cancellationToken);
        
        if (existingProduct == null)
            return ApiResponse<ProductDto>.ErrorResult("Product not found");

        mapper.Map(updateDto, existingProduct);
        var updatedProduct = await repository.UpdateAsync(existingProduct, cancellationToken);
        var productDto = mapper.Map<ProductDto>(updatedProduct);
        
        return ApiResponse<ProductDto>.SuccessResult(productDto, "Product updated successfully");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var exists = await repository.ExistsAsync(id, cancellationToken);
        
        if (!exists)
            return ApiResponse<bool>.ErrorResult("Product not found");

        await repository.DeleteAsync(id, cancellationToken);
        return ApiResponse<bool>.SuccessResult(true, "Product deleted successfully");
    }

    public async Task<ApiResponse<bool>> ExistsAsync(int id, CancellationToken cancellationToken = default)
    {
        var exists = await repository.ExistsAsync(id, cancellationToken);
        return ApiResponse<bool>.SuccessResult(exists);
    }

    private static Expression<Func<Product, bool>> CombineExpressions(
        Expression<Func<Product, bool>> first,
        Expression<Func<Product, bool>> second)
    {
        var parameter = Expression.Parameter(typeof(Product));
        var leftVisitor = new ReplaceExpressionVisitor(first.Parameters[0], parameter);
        var left = leftVisitor.Visit(first.Body);
        var rightVisitor = new ReplaceExpressionVisitor(second.Parameters[0], parameter);
        var right = rightVisitor.Visit(second.Body);
        return Expression.Lambda<Func<Product, bool>>(Expression.AndAlso(left!, right!), parameter);
    }
}

internal class ReplaceExpressionVisitor(Expression oldValue, Expression newValue) : ExpressionVisitor
{
    public override Expression? Visit(Expression? node) =>
        node == oldValue ? newValue : base.Visit(node);
}