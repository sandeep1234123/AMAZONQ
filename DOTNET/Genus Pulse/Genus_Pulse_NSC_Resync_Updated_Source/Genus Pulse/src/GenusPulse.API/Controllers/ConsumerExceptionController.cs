using System.Security.Claims;
using GenusPulse.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/reports/consumer-exception")]
[Authorize]
public sealed class ConsumerExceptionController(IConsumerExceptionRepository repository)
    : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "reports:read")]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        try
        {
            var report = await repository.GetReportAsync(cancellationToken);
            return Ok(new { data = report });
        }
        catch (PostgresException ex) when (ex.SqlState is "3D000" or "28000")
        {
            return DatabaseUnavailable(ex);
        }
    }

    [HttpGet("export/excel")]
    [Authorize(Policy = "reports:read")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> ExportExcel(CancellationToken cancellationToken)
    {
        try
        {
            var file = await repository.ExportMissingConsumersExcelAsync(cancellationToken);
            return File(
                file,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Consumer_Exception_Report_{DateTime.UtcNow:yyyyMMddHHmmss}.xlsx");
        }
        catch (PostgresException ex) when (ex.SqlState is "3D000" or "28000")
        {
            return DatabaseUnavailable(ex);
        }
    }

    [HttpGet("export/csv")]
    [Authorize(Policy = "reports:read")]
    [Produces("text/csv")]
    public async Task<IActionResult> ExportCsv(CancellationToken cancellationToken)
    {
        try
        {
            var file = await repository.ExportMissingConsumersCsvAsync(cancellationToken);
            return File(
                file,
                "text/csv; charset=utf-8",
                $"Consumer_Exception_Report_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
        }
        catch (PostgresException ex) when (ex.SqlState is "3D000" or "28000")
        {
            return DatabaseUnavailable(ex);
        }
    }

    [HttpPost("sync")]
    [Authorize(Policy = "reports:sync")]
    public async Task<IActionResult> Sync(
        [FromBody] ConsumerSyncRequest request,
        CancellationToken cancellationToken)
    {
        var actorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var actorUserId = long.TryParse(actorIdClaim, out var parsedActorId)
            ? parsedActorId
            : 1;

        try
        {
            var result = await repository.SyncMissingAsync(
                request.ConsumerNumbers,
                actorUserId,
                cancellationToken);

            return Ok(new { data = result });
        }
        catch (PostgresException ex) when (ex.SqlState is "3D000" or "28000")
        {
            return DatabaseUnavailable(ex);
        }
    }

    [HttpPost("sync-mobiles")]
    [Authorize(Policy = "reports:sync")]
    public async Task<IActionResult> SyncMobiles(
        [FromBody] ConsumerSyncRequest request,
        CancellationToken cancellationToken)
    {
        var actorIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var actorUserId = long.TryParse(actorIdClaim, out var parsedActorId)
            ? parsedActorId
            : 1;

        try
        {
            var result = await repository.SyncMissingMobilesAsync(
                request.ConsumerNumbers,
                actorUserId,
                cancellationToken);

            return Ok(new { data = result });
        }
        catch (PostgresException ex) when (ex.SqlState is "3D000" or "28000")
        {
            return DatabaseUnavailable(ex);
        }
    }

    private ObjectResult DatabaseUnavailable(PostgresException ex) =>
        StatusCode(503, new
        {
            message =
                ex.SqlState == "3D000"
                    ? "The consumermanagement database does not exist on the configured PostgreSQL server."
                    : "The configured ConsumerConnection credentials cannot access the consumermanagement database."
        });
}

public sealed record ConsumerSyncRequest(
    IReadOnlyCollection<string>? ConsumerNumbers);
