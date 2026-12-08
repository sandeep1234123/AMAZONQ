using Microsoft.AspNetCore.Mvc.RazorPages;
using WebUI.Services;
using WebUI.Models;
using System.Text.Json;

public class IndexModel : PageModel
{
    private readonly IAuditLogService _auditService;
    private readonly ICustomerService _customerService;

    public int TotalAuditLogs { get; set; }
    public int TotalCustomers { get; set; }
    public int Last24HoursLogs { get; set; }
    public int UniqueTables { get; set; }

    public string AuditActionJson { get; set; } = "[]";
    public string CustomerTrendJson { get; set; } = "{}";
    public string TableDistributionJson { get; set; } = "{}";

    public IndexModel(IAuditLogService auditService, ICustomerService customerService)
    {
        _auditService = auditService;
        _customerService = customerService;
    }

    public async Task OnGetAsync()
    {
        var logs = await _auditService.GetAllAsync();
        var customers = await _customerService.GetAllAsync();

        TotalAuditLogs = logs.Count;
        TotalCustomers = customers.Count;

        Last24HoursLogs = logs.Count(x => x.Timestamp >= DateTime.UtcNow.AddHours(-24));
        UniqueTables = logs.Select(x => x.TableName).Distinct().Count();

        AuditActionJson = JsonSerializer.Serialize(new[]
        {
            logs.Count(x => x.Action == "CREATE"),
            logs.Count(x => x.Action == "UPDATE"),
            logs.Count(x => x.Action == "DELETE")
        });

        // Customer Trend Last 7 days
        var trend = Enumerable.Range(0, 7)
            .Select(i => DateTime.UtcNow.Date.AddDays(-i))
            .OrderBy(x => x)
            .Select(day => new {
                Date = day.ToString("dd MMM"),
                Count = customers.Count(c => c.CreatedOn.Date == day)
            }).ToList();

        CustomerTrendJson = JsonSerializer.Serialize(new
        {
            labels = trend.Select(x => x.Date),
            values = trend.Select(x => x.Count)
        });

        // Table distribution
        var dist = logs.GroupBy(l => l.TableName)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToList();

        TableDistributionJson = JsonSerializer.Serialize(new
        {
            labels = dist.Select(x => x.Key),
            values = dist.Select(x => x.Count)
        });
    }
}
