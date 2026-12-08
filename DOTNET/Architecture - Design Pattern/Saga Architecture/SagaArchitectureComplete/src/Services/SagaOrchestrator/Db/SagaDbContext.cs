using Microsoft.EntityFrameworkCore;
using MassTransit;
using SagaOrchestrator.Entity;

public class SagaDbContext : DbContext
{
    public SagaDbContext(DbContextOptions<SagaDbContext> options) : base(options) { }

    public DbSet<OrderSagaState> OrderSagaStates { get; set; } = null!;
    public DbSet<SagaLog> SagaLogs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<OrderSagaState>(entity =>
        {
            entity.HasKey(x => x.CorrelationId);
            entity.Property(x => x.CurrentState).HasMaxLength(50);
            entity.Property(x => x.TotalAmount).HasPrecision(18, 2);
        });

        modelBuilder.Entity<SagaLog>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Event).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Message).HasMaxLength(1000);
        });

        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
