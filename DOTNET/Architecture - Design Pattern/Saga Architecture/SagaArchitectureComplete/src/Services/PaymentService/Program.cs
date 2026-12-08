using MassTransit;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Payment Service", Version = "v1" });
});

// Add Entity Framework
builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseNpgsql("Host=localhost;Port=5432;Database=SagaDemoDb;Username=postgres;Password=root"));

// Add MassTransit
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ProcessPaymentConsumer>();
    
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

// Auto-create database
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    try
    {
        await context.Database.EnsureCreatedAsync();
        Console.WriteLine("✅ Payment Database created successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Payment Database creation error: {ex.Message}");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.MapGet("/api/payments", async (PaymentDbContext context) =>
{
    var payments = await context.Payments.OrderByDescending(p => p.CreatedAt).Take(50).ToListAsync();
    return Results.Ok(payments);
});

// Kill any existing process on port 7004
try
{
    var processes = Process.GetProcessesByName("PaymentService");
    foreach (var process in processes)
    {
        process.Kill();
        process.WaitForExit();
    }
}
catch { }

Console.WriteLine("💳 Payment Service running at https://localhost:7004");
Console.WriteLine("📊 Swagger UI: https://localhost:7004/swagger");

app.Run("https://localhost:7004");

// Database Context
public class PaymentDbContext : DbContext
{
    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }
    
    public DbSet<Payment> Payments { get; set; } = null!;
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Amount).HasPrecision(18, 2);
        });
    }
}

// Models
public class Payment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? TransactionId { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Consumers
public class ProcessPaymentConsumer : IConsumer<ProcessPayment>
{
    private readonly PaymentDbContext _context;

    public ProcessPaymentConsumer(PaymentDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<ProcessPayment> context)
    {
        Console.WriteLine($"💳 Processing payment for Order: {context.Message.OrderId}, Amount: ${context.Message.Amount}");
        
        try
        {
            await Task.Delay(2000); // Simulate payment processing time
            
            // 80% success rate (higher failure rate for expensive orders)
            var successRate = context.Message.Amount > 1000 ? 0.6 : 0.8;
            
            if (new Random().NextDouble() < successRate)
            {
                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    OrderId = context.Message.OrderId,
                    Amount = context.Message.Amount,
                    Status = "Completed",
                    TransactionId = $"TXN_{Guid.NewGuid().ToString("N")[..8]}",
                    CreatedAt = DateTime.UtcNow
                };
                
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();
                
                await context.Publish(new PaymentProcessed
                {
                    OrderId = context.Message.OrderId
                });
                
                Console.WriteLine($"✅ Payment processed for Order: {context.Message.OrderId}");
            }
            else
            {
                var payment = new Payment
                {
                    Id = Guid.NewGuid(),
                    OrderId = context.Message.OrderId,
                    Amount = context.Message.Amount,
                    Status = "Failed",
                    CreatedAt = DateTime.UtcNow
                };
                
                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();
                
                await context.Publish(new PaymentFailed
                {
                    OrderId = context.Message.OrderId,
                    Reason = "Payment declined by bank"
                });
                
                Console.WriteLine($"❌ Payment failed for Order: {context.Message.OrderId}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error processing payment: {ex.Message}");
            
            await context.Publish(new PaymentFailed
            {
                OrderId = context.Message.OrderId,
                Reason = $"Error: {ex.Message}"
            });
        }
    }
}

// Message Contracts
public record ProcessPayment
{
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
}

public record PaymentProcessed
{
    public Guid OrderId { get; init; }
}

public record PaymentFailed
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
}