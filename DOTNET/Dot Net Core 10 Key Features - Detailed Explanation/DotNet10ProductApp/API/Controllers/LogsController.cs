using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductApp.Application.DTOs;
using ProductApp.Infrastructure.Persistence;

namespace ProductApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class LogsController : ControllerBase
{
    private readonly ProductAppDbContext _context;

    public LogsController(ProductAppDbContext context)
    {
        _context = context;
    }

    [HttpGet("app-logs")]
    public async Task<IActionResult> GetAppLogs(
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 50,
        [FromQuery] string? level = null)
    {
        var query = _context.AppLogs.AsQueryable();

        if (!string.IsNullOrEmpty(level))
        {
            query = query.Where(l => l.Level == level);
        }

        var totalCount = await query.CountAsync();
        var logs = await query
            .OrderByDescending(l => l.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new AppLogDto
            {
                Id = l.Id,
                Level = l.Level,
                Message = l.Message,
                Exception = l.Exception,
                Timestamp = l.Timestamp,
                Properties = l.Properties
            })
            .ToListAsync();

        return Ok(new 
        { 
            success = true, 
            data = new 
            { 
                items = logs, 
                totalCount, 
                page, 
                pageSize,
                totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            } 
        });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int page = 1, 
        [FromQuery] int pageSize = 50,
        [FromQuery] string? entityName = null,
        [FromQuery] int? userId = null)
    {
        var query = _context.AuditLogs
            .Include(a => a.User)
            .AsQueryable();

        if (!string.IsNullOrEmpty(entityName))
        {
            query = query.Where(a => a.EntityName == entityName);
        }

        if (userId.HasValue)
        {
            query = query.Where(a => a.UserId == userId.Value);
        }

        var totalCount = await query.CountAsync();
        var logs = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                Username = a.User != null ? a.User.Username : null,
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                OldValues = a.OldValues,
                NewValues = a.NewValues,
                Timestamp = a.Timestamp
            })
            .ToListAsync();

        return Ok(new 
        { 
            success = true, 
            data = new 
            { 
                items = logs, 
                totalCount, 
                page, 
                pageSize,
                totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            } 
        });
    }

    [HttpGet("audit-logs/user/{userId}")]
    public async Task<IActionResult> GetUserAuditLogs(int userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var logs = await _context.AuditLogs
            .Include(a => a.User)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                Username = a.User!.Username,
                Action = a.Action,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                OldValues = a.OldValues,
                NewValues = a.NewValues,
                Timestamp = a.Timestamp
            })
            .ToListAsync();

        return Ok(new { success = true, data = logs });
    }

    [HttpDelete("app-logs/cleanup")]
    public async Task<IActionResult> CleanupAppLogs([FromQuery] int daysOld = 30)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-daysOld);
        var logsToDelete = await _context.AppLogs
            .Where(l => l.Timestamp < cutoffDate)
            .ToListAsync();

        _context.AppLogs.RemoveRange(logsToDelete);
        var deletedCount = await _context.SaveChangesAsync();

        return Ok(new { success = true, data = new { deletedCount } });
    }
}