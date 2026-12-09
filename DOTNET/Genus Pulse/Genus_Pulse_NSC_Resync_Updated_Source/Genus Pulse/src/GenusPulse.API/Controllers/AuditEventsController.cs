using Dapper;
using GenusPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/audit-events")]
[Authorize(Policy = "audit:read")]
public sealed class AuditEventsController(
    DatabaseConnectionFactory connectionFactory,
    DatabaseProfileContext profileContext) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 100)
            return BadRequest(new { message = "Page must be positive and page size must be between 1 and 100." });

        var end = toUtc?.ToUniversalTime() ?? DateTime.UtcNow;
        var start = fromUtc?.ToUniversalTime() ?? end.AddDays(-20);
        if (start >= end)
            return BadRequest(new { message = "The start time must be earlier than the end time." });

        var profileId = profileContext.ProfileId
            ?? throw new InvalidOperationException("No database profile is selected for this request.");
        await using var connection = connectionFactory.CreateForProfile(profileId, "Default");
        const string where = """
            WHERE profile_id = @ProfileId
              AND occurred_at_utc >= @FromUtc
              AND occurred_at_utc < @ToUtc
              AND (
                    @Search IS NULL
                    OR event_name ILIKE @Search
                    OR module_name ILIKE @Search
                    OR COALESCE(user_name, '') ILIKE @Search
                    OR endpoint ILIKE @Search
                    OR COALESCE(correlation_id, '') ILIKE @Search
                  )
            """;

        var parameters = new
        {
            ProfileId = profileId,
            FromUtc = start,
            ToUtc = end,
            Search = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%",
            Offset = (long)(page - 1) * pageSize,
            PageSize = pageSize
        };
        var total = await connection.QuerySingleAsync<long>(
            new CommandDefinition(
                $"SELECT COUNT(*) FROM assetpulse.audit_event {where};",
                parameters,
                cancellationToken: cancellationToken));
        var items = await connection.QueryAsync<AuditEventRow>(
            new CommandDefinition(
                $"""
                 SELECT id, profile_id, event_name, module_name, user_id, user_name, user_role,
                        ip_address, device_information, occurred_at_utc, request_id, correlation_id,
                        old_value::text AS old_value, new_value::text AS new_value, success,
                        response_status, exception_type, exception_message, endpoint, http_method,
                        execution_time_ms, server_name
                 FROM assetpulse.audit_event
                 {where}
                 ORDER BY occurred_at_utc DESC, id DESC
                 LIMIT @PageSize OFFSET @Offset;
                 """,
                parameters,
                cancellationToken: cancellationToken));

        return Ok(new
        {
            data = new
            {
                items,
                totalCount = total,
                page,
                pageSize
            }
        });
    }
}

public sealed record AuditEventRow(
    long Id,
    string ProfileId,
    string EventName,
    string ModuleName,
    long? UserId,
    string? UserName,
    string? UserRole,
    string? IpAddress,
    string? DeviceInformation,
    DateTime OccurredAtUtc,
    string? RequestId,
    string? CorrelationId,
    string? OldValue,
    string? NewValue,
    bool Success,
    int ResponseStatus,
    string? ExceptionType,
    string? ExceptionMessage,
    string Endpoint,
    string HttpMethod,
    long ExecutionTimeMs,
    string ServerName);
