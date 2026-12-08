using Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Domain.Interfaces
{
    public interface IAuditLogRepository
    {
        Task<List<AuditLog>> GetAllAsync(CancellationToken cancellationToken);
        Task<AuditLog?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
        Task<List<AuditLog>> FilterAsync(
            string? tableName,
            string? action,
            string? userId,
            DateTime? fromDate,
            DateTime? toDate,
            CancellationToken cancellationToken);
    }
}
