using AssetPulse.Application.Reports.Queries;
using AssetPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController(IMediator mediator) : ControllerBase
{
    [HttpGet("mco")]
    public async Task<IActionResult> GetMco([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetMcoReportQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today, status, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }

    [HttpGet("nsc")]
    public async Task<IActionResult> GetNsc([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetNscReportQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today, status, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }

    [HttpGet("initial-master-sync")]
    public async Task<IActionResult> GetInitialMasterSync([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetInitialMasterSyncReportQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today, status, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }

    [HttpGet("attribute-change")]
    public async Task<IActionResult> GetAttributeChange([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetAttributeChangeReportQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today, status, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }
}
