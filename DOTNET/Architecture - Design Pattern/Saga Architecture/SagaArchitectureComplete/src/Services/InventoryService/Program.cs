using MassTransit;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Inventory Service", Version = "v1" });
});

// Add Entity Framework
builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseNpgsql("Host=localhost;Port=5432;Database=SagaDemoDb;Username=postgres;Password=root"));

// Add MassTransit
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ReserveInventoryConsumer>();
    x.AddConsumer<ReleaseInventoryConsumer>();
    
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host("localhost", "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });
        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

// Auto-create database and seed inventory
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    try
    {
        await context.Database.EnsureCreatedAsync();
        await SeedInventory(context);
        Console.WriteLine("✅ Inventory Database created successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Inventory Database creation error: {ex.Message}");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.MapGet("/api/inventory", async (InventoryDbContext context) =>
{
    var inventory = await context.InventoryItems.ToListAsync();
    return Results.Ok(inventory);
});

// Kill any existing process on port 7002
try
{
    var processes = Process.GetProcessesByName("InventoryService");
    foreach (var process in processes)
    {
        process.Kill();
        process.WaitForExit();
    }
}
catch { }

Console.WriteLine("📦 Inventory Service running at https://localhost:7002");
Console.WriteLine("📊 Swagger UI: https://localhost:7002/swagger");

app.Run("https://localhost:7002");

static async Task SeedInventory(InventoryDbContext context)
{
    if (await context.InventoryItems.AnyAsync()) return;

    var items = new[]
    {
        new InventoryItem { Id = Guid.NewGuid(), ProductName = "Gaming Laptop", AvailableQuantity = 15, ReservedQuantity = 0 },
        new InventoryItem { Id = Guid.NewGuid(), ProductName = "Wireless Mouse", AvailableQuantity = 50, ReservedQuantity = 0 },
        new InventoryItem { Id = Guid.NewGuid(), ProductName = "Mechanical Keyboard", AvailableQuantity = 25, ReservedQuantity = 0 },
        new InventoryItem { Id = Guid.NewGuid(), ProductName = "4K Monitor", AvailableQuantity = 12, ReservedQuantity = 0 },
        new InventoryItem { Id = Guid.NewGuid(), ProductName = "Smartphone", AvailableQuantity = 8, ReservedQuantity = 0 }
    };

    context.InventoryItems.AddRange(items);
    await context.SaveChangesAsync();
    Console.WriteLine($"✅ Seeded {items.Length} inventory items");
}

// Database Context
public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }
    
    public DbSet<InventoryItem> InventoryItems { get; set; } = null!;
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.ProductName);
        });
    }
}

// Models
public class InventoryItem
{
    public Guid Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int AvailableQuantity { get; set; }
    public int ReservedQuantity { get; set; }
}

// Consumers
public class ReserveInventoryConsumer : IConsumer<ReserveInventory>
{
    private readonly InventoryDbContext _context;

    public ReserveInventoryConsumer(InventoryDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<ReserveInventory> context)
    {
        Console.WriteLine($"📦 Reserving inventory for Order: {context.Message.OrderId}");
        
        try
        {
            bool canReserve = true;
            
            foreach (var item in context.Message.Items)
            {
                var inventoryItem = await _context.InventoryItems
                    .FirstOrDefaultAsync(i => i.ProductName == item.ProductName);
                
                if (inventoryItem == null || inventoryItem.AvailableQuantity < item.Quantity)
                {
                    canReserve = false;
                    break;
                }
            }
            
            if (canReserve)
            {
                // Reserve inventory
                foreach (var item in context.Message.Items)
                {
                    var inventoryItem = await _context.InventoryItems
                        .FirstAsync(i => i.ProductName == item.ProductName);
                    
                    inventoryItem.AvailableQuantity -= item.Quantity;
                    inventoryItem.ReservedQuantity += item.Quantity;
                }
                
                await _context.SaveChangesAsync();
                
                await context.Publish(new InventoryReserved
                {
                    OrderId = context.Message.OrderId
                });
                
                Console.WriteLine($"✅ Inventory reserved for Order: {context.Message.OrderId}");
            }
            else
            {
                await context.Publish(new InventoryFailed
                {
                    OrderId = context.Message.OrderId,
                    Reason = "Insufficient inventory"
                });
                
                Console.WriteLine($"❌ Insufficient inventory for Order: {context.Message.OrderId}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error reserving inventory: {ex.Message}");
            
            await context.Publish(new InventoryFailed
            {
                OrderId = context.Message.OrderId,
                Reason = $"Error: {ex.Message}"
            });
        }
    }
}

public class ReleaseInventoryConsumer : IConsumer<ReleaseInventory>
{
    private readonly InventoryDbContext _context;

    public ReleaseInventoryConsumer(InventoryDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<ReleaseInventory> context)
    {
        Console.WriteLine($"🔄 Releasing inventory for Order: {context.Message.OrderId}");
        
        // In a real implementation, we would track which items were reserved for this order
        // For this demo, we'll just log the compensation
        
        Console.WriteLine($"✅ Inventory released for Order: {context.Message.OrderId}");
    }
}

// Message Contracts
public record ReserveInventory
{
    public Guid OrderId { get; init; }
    public List<OrderItemContract> Items { get; init; } = new();
}

public record OrderItemContract
{
    public Guid ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

public record InventoryReserved
{
    public Guid OrderId { get; init; }
}

public record InventoryFailed
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}

public record ReleaseInventory
{
    public Guid OrderId { get; init; }
}