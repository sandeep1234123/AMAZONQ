using GenusPulse.Application.Dashboard.Queries;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet("executive-summary")]
    public async Task<IActionResult> GetExecutiveSummary([FromQuery] DateTime? date)
    {
        var result = await mediator.Send(new GetExecutiveSummaryQuery(date ?? DateTime.Today));
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("integration-summary")]
    public async Task<IActionResult> GetIntegrationSummary([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await mediator.Send(new GetIntegrationSummaryQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today));
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("daily-trend")]
    public async Task<IActionResult> GetDailyTrend([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await mediator.Send(new GetDailyTrendQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today));
        return Ok(ApiResponse<object>.Ok(result));
    }
}
