
using System.Security.Claims;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.MeterInventory;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/meter-inventory")]
[Authorize]
public sealed class MeterInventoryController(
    IMediator mediator,
    IMeterInventoryRepository repository)
    : ControllerBase
{
    [HttpPost("search")]
    [Authorize(Policy = "meterinventory:read")]
    public async Task<IActionResult> Search(
        [FromBody] MeterNumbersRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new SearchMeterInventoryQuery(
                request.MeterNumbers ?? Array.Empty<string>()),
            cancellationToken);

        return Ok(new
        {
            data = new
            {
                items = result,
                totalCount = result.Count
            }
        });
    }

    [HttpPost("export/excel/{category}")]
    [Authorize(Policy = "meterinventory:read")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public IActionResult ExportExcel(
        string category,
        [FromBody] MeterInventoryExcelExportRequest request)
    {
        var eligible = category.ToLowerInvariant() switch
        {
            "eligible" => true,
            "not-eligible" => false,
            _ => (bool?)null
        };

        if (eligible is null)
        {
            return BadRequest(new
            {
                message = "Choose either the eligible or not-eligible export."
            });
        }

        var rows = request.Rows ?? Array.Empty<MeterInventoryExcelRow>();
        if (rows.Count > 1000 ||
            rows.Any(row =>
                row is null ||
                string.IsNullOrWhiteSpace(row.MeterNo) ||
                row.MeterNo.Length > 50))
        {
            return BadRequest(new
            {
                message = "The export must contain up to 1000 valid meter rows."
            });
        }

        var exportRows = rows
            .Where(row => row.CanMoveToInventory == eligible.Value)
            .ToArray();

        if (exportRows.Length == 0)
        {
            return BadRequest(new
            {
                message = "There are no meters in this export category."
            });
        }

        var file = repository.ExportInspectionExcel(
            exportRows,
            eligible.Value);
        var prefix = eligible.Value ? "Eligible" : "Not_Eligible";

        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{prefix}_Meters_{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    [HttpPost("change-to-inventory")]
    [Authorize(Policy = "meterinventory:execute")]
    public async Task<IActionResult> ChangeToInventory(
        [FromBody] MeterNumbersRequest request,
        CancellationToken cancellationToken)
    {
        var actor =
            User.FindFirst(ClaimTypes.Name)?.Value ??
            User.FindFirst("preferred_username")?.Value ??
            User.Identity?.Name ??
            "unknown";

        var result = await mediator.Send(
            new ChangeMeterInventoryCommand(
                request.MeterNumbers ?? Array.Empty<string>(),
                actor),
            cancellationToken);

        return Ok(new
        {
            data = result,
            message = "Meter inventory operation completed."
        });
    }
}

public sealed record MeterNumbersRequest(
    IReadOnlyCollection<string>? MeterNumbers);
