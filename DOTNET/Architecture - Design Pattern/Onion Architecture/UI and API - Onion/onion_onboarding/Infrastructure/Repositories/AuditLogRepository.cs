using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _db;

    public AuditLogRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<AuditLog>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _db.AuditLogs
            .OrderByDescending(x => x.Timestamp)
            .ToListAsync(cancellationToken);
    }

    public async Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _db.AuditLogs
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<AuditLog>> FilterAsync(
        string? tableName,
        string? action,
        string? userId,
        DateTime? fromDate,
        DateTime? toDate,
        CancellationToken cancellationToken)
    {
        var query = _db.AuditLogs.AsQueryable();

        if (!string.IsNullOrEmpty(tableName))
            query = query.Where(x => x.TableName == tableName);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(x => x.Action == action);

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(x => x.UserId == userId);

        if (fromDate != null)
            query = query.Where(x => x.Timestamp >= fromDate);

        if (toDate != null)
            query = query.Where(x => x.Timestamp <= toDate);

        return await query
            .OrderByDescending(x => x.Timestamp)
            .ToListAsync(cancellationToken);
    }
}
