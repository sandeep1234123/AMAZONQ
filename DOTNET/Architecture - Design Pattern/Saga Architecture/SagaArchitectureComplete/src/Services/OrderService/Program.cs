using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Order Service", Version = "v1" });
});

// Add Entity Framework
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql("Host=localhost;Port=5432;Database=SagaDemoDb;Username=postgres;Password=root"));

// Add JWT Authentication
var jwtKey = "SagaArchitectureSecretKeyForJWTTokenGeneration2024!@#$%";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "SagaAuthService",
            ValidAudience = "SagaClients",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// Add MassTransit
builder.Services.AddMassTransit(x =>
{
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });
    });
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Auto-create database and seed data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    try
    {
        await context.Database.EnsureCreatedAsync();
        await SeedProducts(context);
        Console.WriteLine("✅ Order Service Database and products created successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Order Service Database creation error: {ex.Message}");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Order endpoints
app.MapPost("/api/orders", [Authorize] async (OrderDbContext context, IPublishEndpoint publisher, CreateOrderRequest request) =>
{
    try
    {
        var orderId = Guid.NewGuid();
        
        // Validate products and calculate total
        decimal totalAmount = 0;
        var orderItems = new List<OrderItem>();
        
        foreach (var item in request.Items)
        {
            var product = await context.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId);
            if (product == null)
                return Results.BadRequest($"Product {item.ProductId} not found");
            
            orderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });
            
            totalAmount += product.Price * item.Quantity;
        }
        
        // Create order
        var order = new Order
        {
            Id = orderId,
            CustomerId = request.CustomerId,
            CustomerEmail = request.CustomerEmail,
            TotalAmount = totalAmount,
            Status = "Submitted",
            Items = orderItems,
            CreatedAt = DateTime.UtcNow
        };
        
        context.Orders.Add(order);
        await context.SaveChangesAsync();
        
        // Publish OrderSubmitted event to start SAGA
        await publisher.Publish(new OrderSubmitted
        {
            OrderId = orderId,
            CustomerId = request.CustomerId,
            CustomerEmail = request.CustomerEmail,
            TotalAmount = totalAmount,
            Items = orderItems.Select(i => new OrderItemContract
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        });
        
        Console.WriteLine($"🚀 Order {orderId} created and SAGA started for ${totalAmount:F2}");
        
        return Results.Ok(new { 
            OrderId = orderId,
            TotalAmount = totalAmount,
            Status = "Submitted",
            Message = "Order created successfully, SAGA started"
        });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error creating order: {ex.Message}");
        return Results.Problem("Failed to create order");
    }
});

app.MapGet("/api/orders", [Authorize] async (OrderDbContext context) =>
{
    var orders = await context.Orders
        .Include(o => o.Items)
        .OrderByDescending(o => o.CreatedAt)
        .Take(50)
        .ToListAsync();
    
    return Results.Ok(orders);
});

app.MapGet("/api/orders/{orderId:guid}", [Authorize] async (OrderDbContext context, Guid orderId) =>
{
    var order = await context.Orders
        .Include(o => o.Items)
        .FirstOrDefaultAsync(o => o.Id == orderId);
    
    return order != null ? Results.Ok(order) : Results.NotFound();
});

app.MapGet("/api/products", async (OrderDbContext context) =>
{
    var products = await context.Products.ToListAsync();
    return Results.Ok(products);
});

// Kill any existing process on port 7001
try
{
    var processes = Process.GetProcessesByName("OrderService");
    foreach (var process in processes)
    {
        process.Kill();
        process.WaitForExit();
    }
}
catch { }

Console.WriteLine("🛒 Order Service running at https://localhost:7001");
Console.WriteLine("📊 Swagger UI: https://localhost:7001/swagger");

app.Run("https://localhost:7001");

static async Task SeedProducts(OrderDbContext context)
{
    if (await context.Products.AnyAsync()) return;

    var products = new[]
    {
        new Product { Id = Guid.NewGuid(), Name = "Gaming Laptop", Price = 1299.99m, StockQuantity = 15, Category = "Electronics" },
        new Product { Id = Guid.NewGuid(), Name = "Wireless Mouse", Price = 29.99m, StockQuantity = 50, Category = "Electronics" },
        new Product { Id = Guid.NewGuid(), Name = "Mechanical Keyboard", Price = 89.99m, StockQuantity = 25, Category = "Electronics" },
        new Product { Id = Guid.NewGuid(), Name = "4K Monitor", Price = 399.99m, StockQuantity = 12, Category = "Electronics" },
        new Product { Id = Guid.NewGuid(), Name = "Smartphone", Price = 899.99m, StockQuantity = 8, Category = "Electronics" }
    };

    context.Products.AddRange(products);
    await context.SaveChangesAsync();
    Console.WriteLine($"✅ Seeded {products.Length} products");
}

// Database Context
public class OrderDbContext : DbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }
    
    public DbSet<Order> Orders { get; set; } = null!;
    public DbSet<Product> Products { get; set; } = null!;
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
            entity.OwnsMany(x => x.Items, item =>
            {
                item.Property(x => x.UnitPrice).HasPrecision(18, 2);
            });
        });
        
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Price).HasPrecision(18, 2);
        });
    }
}

// Models
public class Order
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<OrderItem> Items { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CancellationReason { get; set; }
}

public class OrderItem
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class Product
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string Category { get; set; } = string.Empty;
}

// DTOs
public class CreateOrderRequest
{
    public Guid CustomerId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderItemRequest
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
}

// Message Contracts
public record OrderSubmitted
{
    public Guid OrderId { get; init; }
    public Guid CustomerId { get; init; }
    public string CustomerEmail { get; init; } = string.Empty;
    public decimal TotalAmount { get; init; }
    public List<OrderItemContract> Items { get; init; } = new();
}

public record OrderItemContract
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}