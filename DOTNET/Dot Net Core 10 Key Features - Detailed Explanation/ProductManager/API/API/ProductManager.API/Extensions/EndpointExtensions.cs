using Microsoft.AspNetCore.Http.HttpResults;
using ProductManager.API.Filters;
using ProductManager.Application.Common;
using ProductManager.Application.DTOs;
using ProductManager.Application.Services;

namespace ProductManager.API.Extensions;

/// <summary>
/// Extension methods for mapping endpoints using .NET 10 Minimal APIs
/// </summary>
public static class EndpointExtensions
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products")
            .WithTags("Products")
            .WithOpenApi();

        // GET /api/products
        group.MapGet("/", GetAllProducts)
            .WithName("GetAllProducts")
            .WithSummary("Get all products with pagination and filtering")
            .Produces<ApiResponse<PagedResult<ProductDto>>>();

        // GET /api/products/{id}
        group.MapGet("/{id:int}", GetProductById)
            .WithName("GetProductById")
            .WithSummary("Get a product by ID")
            .Produces<ApiResponse<ProductDto>>()
            .Produces(404);

        // POST /api/products
        group.MapPost("/", CreateProduct)
            .WithName("CreateProduct")
            .WithSummary("Create a new product")
            .AddEndpointFilter<ValidationFilter<CreateProductDto>>()
            .Produces<ApiResponse<ProductDto>>(201)
            .Produces(400);

        // PUT /api/products/{id}
        group.MapPut("/{id:int}", UpdateProduct)
            .WithName("UpdateProduct")
            .WithSummary("Update an existing product")
            .AddEndpointFilter<ValidationFilter<UpdateProductDto>>()
            .Produces<ApiResponse<ProductDto>>()
            .Produces(404)
            .Produces(400);

        // DELETE /api/products/{id}
        group.MapDelete("/{id:int}", DeleteProduct)
            .WithName("DeleteProduct")
            .WithSummary("Delete a product")
            .Produces<ApiResponse<bool>>()
            .Produces(404);

        // GET /api/products/{id}/exists
        group.MapGet("/{id:int}/exists", CheckProductExists)
            .WithName("CheckProductExists")
            .WithSummary("Check if a product exists")
            .Produces<ApiResponse<bool>>();
    }

    private static async Task<Results<Ok<ApiResponse<PagedResult<ProductDto>>>, BadRequest<ApiResponse<PagedResult<ProductDto>>>>> GetAllProducts(
        IProductService productService,
        [AsParameters] ProductQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await productService.GetAllAsync(query, cancellationToken);
        return result.Success ? TypedResults.Ok(result) : TypedResults.BadRequest(result);
    }

    private static async Task<Results<Ok<ApiResponse<ProductDto>>, NotFound<ApiResponse<ProductDto>>>> GetProductById(
        int id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var result = await productService.GetByIdAsync(id, cancellationToken);
        return result.Success ? TypedResults.Ok(result) : TypedResults.NotFound(result);
    }

    private static async Task<Results<Created<ApiResponse<ProductDto>>, BadRequest<ApiResponse<ProductDto>>>> CreateProduct(
        CreateProductDto createDto,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var result = await productService.CreateAsync(createDto, cancellationToken);
        
        if (result.Success && result.Data != null)
        {
            return TypedResults.Created($"/api/products/{result.Data.Id}", result);
        }
        
        return TypedResults.BadRequest(result);
    }

    private static async Task<Results<Ok<ApiResponse<ProductDto>>, NotFound<ApiResponse<ProductDto>>, BadRequest<ApiResponse<ProductDto>>>> UpdateProduct(
        int id,
        UpdateProductDto updateDto,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var result = await productService.UpdateAsync(id, updateDto, cancellationToken);
        
        return result.Success switch
        {
            true => TypedResults.Ok(result),
            false when result.Message == "Product not found" => TypedResults.NotFound(result),
            _ => TypedResults.BadRequest(result)
        };
    }

    private static async Task<Results<Ok<ApiResponse<bool>>, NotFound<ApiResponse<bool>>>> DeleteProduct(
        int id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var result = await productService.DeleteAsync(id, cancellationToken);
        return result.Success ? TypedResults.Ok(result) : TypedResults.NotFound(result);
    }

    private static async Task<Ok<ApiResponse<bool>>> CheckProductExists(
        int id,
        IProductService productService,
        CancellationToken cancellationToken)
    {
        var result = await productService.ExistsAsync(id, cancellationToken);
        return TypedResults.Ok(result);
    }
}