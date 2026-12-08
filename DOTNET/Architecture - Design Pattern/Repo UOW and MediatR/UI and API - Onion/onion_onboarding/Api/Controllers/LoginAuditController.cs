using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class LoginAuditController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public LoginAuditController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetAllUsers()
    {
        var userManager = HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var users = await userManager.Users
            .Select(u => new { u.Id, u.UserName, u.FullName })
            .ToListAsync();
        return Ok(users);
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetLoginStats()
    {
        var loginAudits = await _context.AuditLogs
            .Where(a => a.TableName == "Authentication")
            .OrderByDescending(a => a.Timestamp)
            .ToListAsync();

        var stats = new
        {
            totalLogins = loginAudits.Count(a => a.Action == "LOGIN_SUCCESS"),
            failedLogins = loginAudits.Count(a => a.Action == "LOGIN_FAILED"),
            logouts = loginAudits.Count(a => a.Action == "LOGOUT"),
            uniqueUsers = loginAudits.Where(a => a.Action == "LOGIN_SUCCESS").Select(a => a.UserId).Distinct().Count(),
            recentActivity = loginAudits.Take(10).Select(a => new
            {
                a.Action,
                a.UserId,
                a.Details,
                a.Timestamp
            }).ToList(),
            dailyStats = loginAudits
                .Where(a => a.Timestamp >= DateTime.UtcNow.AddDays(-7))
                .GroupBy(a => a.Timestamp.Date)
                .Select(g => new
                {
                    date = g.Key.ToString("yyyy-MM-dd"),
                    logins = g.Count(a => a.Action == "LOGIN_SUCCESS"),
                    failures = g.Count(a => a.Action == "LOGIN_FAILED"),
                    logouts = g.Count(a => a.Action == "LOGOUT")
                })
                .OrderBy(x => x.date)
                .ToList()
        };

        return Ok(stats);
    }
}