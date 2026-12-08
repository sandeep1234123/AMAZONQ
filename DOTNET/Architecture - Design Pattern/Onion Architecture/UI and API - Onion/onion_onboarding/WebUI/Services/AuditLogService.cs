using System.Net.Http.Json;
using System.Web;
using WebUI.Models;

namespace WebUI.Services;


public class AuditLogService : IAuditLogService
{
    private readonly HttpClient _http;

    public AuditLogService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<AuditLogDto>> GetAllAsync()
        => await _http.GetFromJsonAsync<List<AuditLogDto>>("auditlog") ?? new();

    public async Task<AuditLogDto?> GetByIdAsync(Guid id)
        => await _http.GetFromJsonAsync<AuditLogDto>($"auditlog/{id}");

    public async Task<List<AuditLogDto>> FilterAsync(string? table, string? action, string? userId, DateTime? from, DateTime? to)
    {
        var query = HttpUtility.ParseQueryString(string.Empty);
        if (!string.IsNullOrWhiteSpace(table)) query["tableName"] = table;
        if (!string.IsNullOrWhiteSpace(action)) query["action"] = action;
        if (!string.IsNullOrWhiteSpace(userId)) query["userId"] = userId;
        if (from.HasValue) query["fromDate"] = from.Value.ToString("o");
        if (to.HasValue) query["toDate"] = to.Value.ToString("o");

        var url = "auditlog";
        var q = query.ToString();
        if (!string.IsNullOrWhiteSpace(q)) url += "/filter?" + q;

        return await _http.GetFromJsonAsync<List<AuditLogDto>>(url) ?? new();
    }
}