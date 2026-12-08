using WebUI.Models;

namespace WebUI.Services;

public interface IAuditLogService
{
    Task<List<AuditLogDto>> GetAllAsync();
    Task<AuditLogDto?> GetByIdAsync(Guid id);
    Task<List<AuditLogDto>> FilterAsync(string? table, string? action, string? userId, DateTime? from, DateTime? to);
}
