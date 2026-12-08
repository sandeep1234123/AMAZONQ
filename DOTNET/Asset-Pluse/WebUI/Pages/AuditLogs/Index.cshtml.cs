using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebUI.Models;
using WebUI.Services;

namespace WebUI.Pages.AuditLogs;
public class IndexModel : PageModel
{
    private readonly IAuditLogService _service;
    public IndexModel(IAuditLogService service) => _service = service;

    public List<AuditLogDto> Logs { get; set; } = new();

    [BindProperty]
    public string? TableName { get; set; }
    [BindProperty]
    public string? Action { get; set; }
    [BindProperty]
    public string? UserId { get; set; }
    [BindProperty]
    public DateTime? FromDate { get; set; }
    [BindProperty]
    public DateTime? ToDate { get; set; }

    public async Task OnGetAsync()
    {
        Logs = await _service.GetAllAsync();
    }

    public async Task OnPostFilterAsync()
    {
        Logs = await _service.FilterAsync(TableName, Action, UserId, FromDate, ToDate);
    }
}
