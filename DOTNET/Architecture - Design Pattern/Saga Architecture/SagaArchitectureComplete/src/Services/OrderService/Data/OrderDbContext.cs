using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Database;
using OrderModel = OrderService.Models.Order;
using OrderItemModel = OrderService.Models.OrderItem;
using OrderStatusHistoryModel = OrderService.Models.OrderStatusHistory;

namespace OrderService.Data;

/// <summary>
/// Database context for the Order Service
/// Manages order-related entities and their relationships
/// </summary>
public class OrderDbContext : BaseDbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
    {
    }

    public DbSet<OrderModel> Orders { get; set; } = null!;
    public DbSet<OrderItemModel> OrderItems { get; set; } = null!;
    public DbSet<OrderStatusHistoryModel> OrderStatusHistories { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Order entity
        modelBuilder.Entity<OrderModel>(entity =>
        {
            entity.HasKey(x => x.Id);
            
            // Indexes for performance
            entity.HasIndex(x => x.CustomerId);
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.CreatedAt);
            
            // Configure properties
            entity.Property(x => x.CustomerEmail)
                .HasMaxLength(255)
                .IsRequired();
                
            entity.Property(x => x.TotalAmount)
                .HasPrecision(18, 2);
                
            entity.Property(x => x.CancellationReason)
                .HasMaxLength(1000);

            // Configure relationships
            entity.HasMany(x => x.Items)
                .WithOne(x => x.Order)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasMany(x => x.StatusHistory)
                .WithOne(x => x.Order)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure OrderItem entity
        modelBuilder.Entity<OrderItemModel>(entity =>
        {
            entity.HasKey(x => x.Id);
            
            // Indexes
            entity.HasIndex(x => x.OrderId);
            entity.HasIndex(x => x.ProductId);
            
            // Configure properties
            entity.Property(x => x.ProductName)
                .HasMaxLength(255)
                .IsRequired();
                
            entity.Property(x => x.UnitPrice)
                .HasPrecision(18, 2);
                
            entity.Property(x => x.Quantity)
                .IsRequired();
        });

        // Configure OrderStatusHistory entity
        modelBuilder.Entity<OrderStatusHistoryModel>(entity =>
        {
            entity.HasKey(x => x.Id);
            
            // Indexes
            entity.HasIndex(x => x.OrderId);
            entity.HasIndex(x => x.ChangedAt);
            
            // Configure properties
            entity.Property(x => x.Reason)
                .HasMaxLength(500);
        });
    }
}