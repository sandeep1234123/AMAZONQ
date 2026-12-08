using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AuditLog>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.TableName).IsRequired().HasMaxLength(200);
            b.Property(x => x.Action).IsRequired().HasMaxLength(50);
            b.Property(x => x.UserId).IsRequired().HasMaxLength(200);
            b.Property(x => x.Timestamp).IsRequired();
            b.Property(x => x.Details).HasColumnType("text");
        });
    }
}
