using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<Customer> Customers { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<MCOReport> MCOReport { get; set; } = null!;

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {

    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Customer table
        modelBuilder.Entity<Customer>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.ConsumerName).IsRequired().HasMaxLength(250);
            b.Property(x => x.MobileNumber).HasMaxLength(20);
        });
        // AuditLog table
        modelBuilder.Entity<AuditLog>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.TableName).IsRequired();
            b.Property(x => x.Action).IsRequired();
            b.Property(x => x.Timestamp).IsRequired();

            // Map dictionaries to PostgreSQL JSONB
            b.Property(x => x.KeyValues).HasColumnType("jsonb").IsRequired(false);
            b.Property(x => x.NewValues).HasColumnType("jsonb").IsRequired(false);
            b.Property(x => x.OldValues).HasColumnType("jsonb").IsRequired(false);

        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var auditEntries = OnBeforeSaveChanges();

        var result = await base.SaveChangesAsync(cancellationToken);

        await OnAfterSaveChanges(auditEntries);

        return result;
    }

    private List<AuditEntry> OnBeforeSaveChanges()
    {
        ChangeTracker.DetectChanges();
        var auditEntries = new List<AuditEntry>();
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || entry.State == EntityState.Detached || entry.State == EntityState.Unchanged)
                continue;

            var auditEntry = new AuditEntry(entry)
            {
                TableName = entry.Metadata.ClrType.Name,
                UserId = "system" // Replace with actual user if needed
            };
            foreach (var prop in entry.Properties)
            {
                var propertyName = prop.Metadata.Name;

                if (entry.State == EntityState.Added)
                {
                    auditEntry.Action = "CREATE";
                    auditEntry.NewValues[propertyName] = prop.CurrentValue;
                }
                else if (entry.State == EntityState.Modified)
                {
                    if (prop.IsModified)
                    {
                        auditEntry.Action = "UPDATE";
                        auditEntry.OldValues[propertyName] = prop.OriginalValue;
                        auditEntry.NewValues[propertyName] = prop.CurrentValue;
                    }
                }
                else if (entry.State == EntityState.Deleted)
                {
                    auditEntry.Action = "DELETE";
                    auditEntry.OldValues[propertyName] = prop.OriginalValue;
                }

                if (prop.Metadata.IsPrimaryKey())
                    auditEntry.KeyValues[propertyName] = prop.CurrentValue ?? prop.OriginalValue;
            }
            auditEntries.Add(auditEntry);
        }
        return auditEntries;
    }

    private async Task OnAfterSaveChanges(List<AuditEntry> auditEntries)
    {
        if (auditEntries.Count == 0) return;

        foreach (var entry in auditEntries)
        {
            AuditLogs.Add(entry.ToAuditLog());
        }

        // Save audit logs without recursion
        await base.SaveChangesAsync();
    }

    // Optional: Ensure DB and tables exist on startup
    public async Task EnsureDatabaseCreatedAsync()
    {
        await Database.EnsureCreatedAsync();
    }
}

