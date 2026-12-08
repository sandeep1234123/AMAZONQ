# 🏗️ Architecture Deep Dive

## Clean Architecture Implementation

This application implements Clean Architecture (also known as Onion Architecture) with four distinct layers:

### 1. Domain Layer (Core)
**Location**: `ProductManager.Domain`
**Dependencies**: None (Pure business logic)

```
Domain/
├── Entities/
│   └── Product.cs          # Core business entity
├── Common/
│   └── BaseEntity.cs       # Base class for all entities
└── Interfaces/
    └── IRepository.cs      # Repository contract
```

**Key Features**:
- **Pure Business Logic**: No external dependencies
- **Entity Definitions**: Core business objects
- **Domain Interfaces**: Contracts for data access
- **Business Rules**: Domain-specific validation

**Example - Product Entity**:
```csharp
public class Product : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    
    [Range(0.01, double.MaxValue)]
    public decimal Price { get; set; }
    
    // Business logic methods can be added here
    public bool IsLowStock() => Stock <= 10;
}
```

### 2. Application Layer (Use Cases)
**Location**: `ProductManager.Application`
**Dependencies**: Domain Layer

```
Application/
├── Services/
│   ├── IProductService.cs   # Service interface
│   └── ProductService.cs    # Business logic implementation
├── DTOs/
│   └── ProductDto.cs        # Data transfer objects
├── Validators/
│   └── CreateProductValidator.cs # Input validation
├── Mappings/
│   └── ProductMappingProfile.cs  # AutoMapper profiles
└── Common/
    └── PagedResult.cs       # Common response types
```

**Key Features**:
- **Use Cases**: Application-specific business rules
- **DTOs**: Data contracts for API communication
- **Validation**: Input validation using FluentValidation
- **Mapping**: Entity to DTO transformations
- **Service Interfaces**: Abstraction for business operations

**Example - Product Service**:
```csharp
public class ProductService(IRepository<Product> repository, IMapper mapper) : IProductService
{
    public async Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto createDto, CancellationToken cancellationToken = default)
    {
        var product = mapper.Map<Product>(createDto);
        var createdProduct = await repository.AddAsync(product, cancellationToken);
        var productDto = mapper.Map<ProductDto>(createdProduct);
        
        return ApiResponse<ProductDto>.SuccessResult(productDto, "Product created successfully");
    }
}
```

### 3. Infrastructure Layer (Data Access)
**Location**: `ProductManager.Infrastructure`
**Dependencies**: Domain Layer, Application Layer

```
Infrastructure/
├── Data/
│   └── AppDbContext.cs      # EF Core DbContext
├── Repositories/
│   └── Repository.cs        # Generic repository implementation
└── Extensions/
    └── ServiceCollectionExtensions.cs # DI registration
```

**Key Features**:
- **Data Access**: EF Core implementation
- **Repository Pattern**: Generic repository for CRUD operations
- **Database Configuration**: Entity configurations
- **External Services**: Third-party integrations

**Example - DbContext with Primary Constructor**:
```csharp
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
            // Additional configurations...
        });
    }
}
```

### 4. API Layer (Presentation)
**Location**: `ProductManager.API`
**Dependencies**: Application Layer, Infrastructure Layer

```
API/
├── Endpoints/
│   └── ProductEndpoints.cs  # Minimal API endpoints
├── Middleware/
│   └── GlobalExceptionHandler.cs # Error handling
├── Filters/
│   └── ValidationFilter.cs  # Endpoint filters
└── Extensions/
    └── EndpointExtensions.cs # Endpoint mapping
```

**Key Features**:
- **Minimal APIs**: Modern .NET endpoint definitions
- **Global Exception Handling**: Centralized error management
- **Endpoint Filters**: Cross-cutting concerns
- **OpenAPI Integration**: Automatic documentation

**Example - Minimal API with Typed Results**:
```csharp
group.MapPost("/", CreateProduct)
    .WithName("CreateProduct")
    .WithSummary("Create a new product")
    .AddEndpointFilter<ValidationFilter<CreateProductDto>>()
    .Produces<ApiResponse<ProductDto>>(201)
    .Produces(400);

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
```

## Dependency Flow

```
API Layer
    ↓ (depends on)
Application Layer
    ↓ (depends on)
Domain Layer
    ↑ (implemented by)
Infrastructure Layer
```

**Key Principles**:
1. **Dependency Inversion**: High-level modules don't depend on low-level modules
2. **Separation of Concerns**: Each layer has a single responsibility
3. **Testability**: Easy to mock dependencies for unit testing
4. **Maintainability**: Changes in outer layers don't affect inner layers

## .NET 8 Modern Features Used

### 1. Primary Constructors
**Before**:
```csharp
public class ProductService : IProductService
{
    private readonly IRepository<Product> _repository;
    private readonly IMapper _mapper;

    public ProductService(IRepository<Product> repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }
}
```

**After (.NET 8)**:
```csharp
public class ProductService(IRepository<Product> repository, IMapper mapper) : IProductService
{
    // Fields are automatically created and assigned
}
```

### 2. Collection Expressions
**Before**:
```csharp
public ICollection<Task> Tasks { get; set; } = new List<Task>();
```

**After (.NET 8)**:
```csharp
public ICollection<Task> Tasks { get; set; } = [];
```

### 3. Record Types for DTOs
**Benefits**:
- Immutable by default
- Value-based equality
- Concise syntax
- Better performance

```csharp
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
```

### 4. Global Exception Handling
**New IExceptionHandler Interface**:
```csharp
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, 
        Exception exception, 
        CancellationToken cancellationToken)
    {
        logger.LogError(exception, "An unhandled exception occurred: {Message}", exception.Message);

        var problemDetails = new ProblemDetails
        {
            Instance = httpContext.Request.Path,
            Status = GetStatusCode(exception),
            Title = GetTitle(exception),
            Detail = exception.Message
        };

        httpContext.Response.StatusCode = problemDetails.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
```

### 5. Endpoint Filters
**Reusable Cross-Cutting Concerns**:
```csharp
public class ValidationFilter<T> : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var validator = context.HttpContext.RequestServices.GetService<IValidator<T>>();
        
        if (validator != null)
        {
            var request = context.Arguments.OfType<T>().FirstOrDefault();
            if (request != null)
            {
                var validationResult = await validator.ValidateAsync(request);
                if (!validationResult.IsValid)
                {
                    return Results.ValidationProblem(validationResult.ToDictionary());
                }
            }
        }

        return await next(context);
    }
}
```

## React Frontend Architecture

### Component Hierarchy
```
App
├── Layout
│   ├── Sidebar
│   └── Header
└── Pages
    ├── Dashboard
    ├── ProductList
    │   └── ProductCard
    ├── CreateProduct
    │   └── ProductForm
    ├── EditProduct
    │   └── ProductForm
    └── ProductDetail
```

### State Management Strategy

#### Server State (React Query)
- **Product Data**: Cached and synchronized with server
- **Mutations**: Optimistic updates with rollback
- **Background Refetching**: Keeps data fresh

```typescript
export const useProducts = (query: ProductQueryDto = {}) => {
  return useQuery({
    queryKey: productKeys.list(query),
    queryFn: () => productApi.getAll(query),
    staleTime: 5 * 60 * 1000, // 5 minutes
    gcTime: 10 * 60 * 1000, // 10 minutes
  });
};
```

#### Client State (React Hooks)
- **Form State**: Local component state
- **UI State**: Loading, error states
- **Navigation**: React Router

### API Integration Pattern

#### Service Layer
```typescript
export const productApi = {
  getAll: async (query: ProductQueryDto = {}): Promise<ApiResponse<PagedResult<Product>>> => {
    const params = new URLSearchParams();
    // Build query parameters...
    const response = await apiClient.get<ApiResponse<PagedResult<Product>>>(`/products?${params}`);
    return response.data;
  },
  // Other methods...
};
```

#### Custom Hooks
```typescript
export const useCreateProduct = () => {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (product: CreateProductDto) => productApi.create(product),
    onSuccess: (data) => {
      if (data.success) {
        queryClient.invalidateQueries({ queryKey: productKeys.lists() });
        toast.success(data.message || 'Product created successfully!');
      }
    },
  });
};
```

## Performance Optimizations

### Backend Optimizations

1. **Database Indexing**:
```sql
CREATE INDEX idx_products_name ON products(name);
CREATE INDEX idx_products_category ON products(category);
CREATE INDEX idx_products_is_active ON products(is_active);
```

2. **EF Core Query Optimization**:
```csharp
public async Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(
    int page, 
    int pageSize, 
    Expression<Func<T, bool>>? filter = null,
    Expression<Func<T, object>>? orderBy = null,
    bool ascending = true,
    CancellationToken cancellationToken = default)
{
    var query = _dbSet.AsQueryable();

    if (filter != null)
        query = query.Where(filter);

    var totalCount = await query.CountAsync(cancellationToken);

    if (orderBy != null)
    {
        query = ascending 
            ? query.OrderBy(orderBy) 
            : query.OrderByDescending(orderBy);
    }

    var items = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(cancellationToken);

    return (items, totalCount);
}
```

3. **Response Caching**:
```csharp
app.UseResponseCaching();
```

### Frontend Optimizations

1. **React Query Caching**:
```typescript
const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 5 * 60 * 1000, // 5 minutes
      gcTime: 10 * 60 * 1000, // 10 minutes
    },
  },
});
```

2. **Code Splitting**:
```typescript
const Dashboard = lazy(() => import('./pages/Dashboard'));
const ProductList = lazy(() => import('./pages/ProductList'));
```

3. **Optimistic Updates**:
```typescript
const updateProduct = useMutation({
  mutationFn: ({ id, product }: { id: number; product: UpdateProductDto }) =>
    productApi.update(id, product),
  onMutate: async ({ id, product }) => {
    // Cancel outgoing refetches
    await queryClient.cancelQueries({ queryKey: productKeys.detail(id) });
    
    // Snapshot previous value
    const previousProduct = queryClient.getQueryData(productKeys.detail(id));
    
    // Optimistically update
    queryClient.setQueryData(productKeys.detail(id), (old: any) => ({
      ...old,
      data: { ...old.data, ...product }
    }));
    
    return { previousProduct };
  },
  onError: (err, variables, context) => {
    // Rollback on error
    if (context?.previousProduct) {
      queryClient.setQueryData(productKeys.detail(variables.id), context.previousProduct);
    }
  },
});
```

## Security Considerations

### Backend Security

1. **Input Validation**:
```csharp
public class CreateProductValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required")
            .MaximumLength(100).WithMessage("Product name cannot exceed 100 characters");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0");
    }
}
```

2. **CORS Configuration**:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});
```

3. **HTTPS Enforcement**:
```csharp
app.UseHttpsRedirection();
```

### Frontend Security

1. **XSS Prevention**: React's built-in JSX escaping
2. **API Error Handling**: Proper error boundaries
3. **Input Sanitization**: Form validation

## Testing Strategy

### Backend Testing

1. **Unit Tests**:
```csharp
[Test]
public async Task CreateProduct_ValidInput_ReturnsSuccess()
{
    // Arrange
    var createDto = new CreateProductDto("Test Product", 10.99m);
    var mockRepository = new Mock<IRepository<Product>>();
    var mockMapper = new Mock<IMapper>();
    
    // Act
    var service = new ProductService(mockRepository.Object, mockMapper.Object);
    var result = await service.CreateAsync(createDto);
    
    // Assert
    Assert.IsTrue(result.Success);
}
```

2. **Integration Tests**:
```csharp
[Test]
public async Task GetProducts_ReturnsPagedResults()
{
    // Arrange
    var client = _factory.CreateClient();
    
    // Act
    var response = await client.GetAsync("/api/products");
    
    // Assert
    response.EnsureSuccessStatusCode();
    var content = await response.Content.ReadAsStringAsync();
    var result = JsonSerializer.Deserialize<ApiResponse<PagedResult<ProductDto>>>(content);
    Assert.IsNotNull(result.Data);
}
```

### Frontend Testing

1. **Component Tests**:
```typescript
test('renders product card with correct information', () => {
  const product = {
    id: 1,
    name: 'Test Product',
    price: 10.99,
    // ... other properties
  };
  
  render(<ProductCard product={product} />);
  
  expect(screen.getByText('Test Product')).toBeInTheDocument();
  expect(screen.getByText('$10.99')).toBeInTheDocument();
});
```

2. **Hook Tests**:
```typescript
test('useProducts returns data correctly', async () => {
  const { result } = renderHook(() => useProducts(), {
    wrapper: createQueryWrapper(),
  });
  
  await waitFor(() => {
    expect(result.current.isSuccess).toBe(true);
  });
  
  expect(result.current.data).toBeDefined();
});
```

This architecture provides a solid foundation for building scalable, maintainable applications using modern .NET 8 and React technologies.