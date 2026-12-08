using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Domain.Entities;
using Domain.Interfaces;

namespace WebUI.Pages.AuditLogs;
public class IndexModel : PageModel
{
    private readonly IUnitOfWork _uow;
    public IndexModel(IUnitOfWork uow) => _uow = uow;

    public List<AuditLog> Logs { get; set; } = new();

    [BindProperty]
    public string? TableName { get; set; }
    [BindProperty]
    public string? ActionType { get; set; }
    [BindProperty]
    public string? UserId { get; set; }
    [BindProperty]
    public DateTime? FromDate { get; set; }
    [BindProperty]
    public DateTime? ToDate { get; set; }

    public void OnGet()
    {
        Logs = _uow.AuditLogs.GetAllAsync().GetAwaiter().GetResult().ToList();
    }

    public void OnPostFilter()
    {
        var query = _uow.AuditLogs.FindAsync(x =>
            (string.IsNullOrEmpty(TableName) || x.TableName.Contains(TableName)) &&
            (string.IsNullOrEmpty(ActionType) || x.Action == ActionType) &&
            (string.IsNullOrEmpty(UserId) || x.UserId.Contains(UserId)) &&
            (!FromDate.HasValue || x.Timestamp >= FromDate.Value.ToUniversalTime()) &&
            (!ToDate.HasValue || x.Timestamp <= ToDate.Value.ToUniversalTime())
        ).GetAwaiter().GetResult();

        Logs = query.ToList();
    }
}
