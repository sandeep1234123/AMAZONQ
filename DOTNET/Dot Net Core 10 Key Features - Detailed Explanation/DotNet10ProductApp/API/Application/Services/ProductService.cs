using ProductApp.Application.DTOs;
using ProductApp.Application.Interfaces;
using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Repositories;

namespace ProductApp.Application.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<ProductDto>> GetAllAsync()
    {
        var products = await _repository.GetAllAsync();
        return products.Select(p => new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Price = p.Price,
            ImageUrl = p.ImageUrl,
            ImageBase64 = p.ImageBase64,
            CreatedAt = p.CreatedAt
        });
    }

    public async Task<ProductDto?> GetByIdAsync(int id)
    {
        var product = await _repository.GetByIdAsync(id);
        return product == null ? null : new ProductDto
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            ImageUrl = product.ImageUrl,
            ImageBase64 = product.ImageBase64,
            CreatedAt = product.CreatedAt
        };
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto createDto)
    {
        var product = new Product
        {
            Name = createDto.Name,
            Description = createDto.Description,
            Price = createDto.Price,
            ImageUrl = createDto.ImageUrl,
            ImageBase64 = createDto.ImageBase64
        };

        var created = await _repository.CreateAsync(product);
        return new ProductDto
        {
            Id = created.Id,
            Name = created.Name,
            Description = created.Description,
            Price = created.Price,
            ImageUrl = created.ImageUrl,
            ImageBase64 = created.ImageBase64,
            CreatedAt = created.CreatedAt
        };
    }

    public async Task<ProductDto?> UpdateAsync(int id, UpdateProductDto updateDto)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing == null) return null;

        if (!string.IsNullOrEmpty(updateDto.Name))
            existing.Name = updateDto.Name;
        if (!string.IsNullOrEmpty(updateDto.Description))
            existing.Description = updateDto.Description;
        if (updateDto.Price.HasValue)
            existing.Price = updateDto.Price.Value;
        if (updateDto.ImageUrl != null)
            existing.ImageUrl = updateDto.ImageUrl;
        if (updateDto.ImageBase64 != null)
            existing.ImageBase64 = updateDto.ImageBase64;

        var updated = await _repository.UpdateAsync(existing);
        return updated == null ? null : new ProductDto
        {
            Id = updated.Id,
            Name = updated.Name,
            Description = updated.Description,
            Price = updated.Price,
            ImageUrl = updated.ImageUrl,
            ImageBase64 = updated.ImageBase64,
            CreatedAt = updated.CreatedAt
        };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        return await _repository.DeleteAsync(id);
    }
}