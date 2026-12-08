using GenusPulse.Application.Dashboard.Queries;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController(IMediator mediator, IDashboardRepository repository) : ControllerBase
{
    [HttpGet("summary")]
    [Authorize(Policy = "dashboard:read")]
    public async Task<IActionResult> GetSummary()
    {
        var result = await mediator.Send(new GetDashboardSummaryQuery());
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("status-overview")]
    [Authorize(Policy = "dashboard:read")]
    public async Task<IActionResult> GetStatusOverview()
    {
        var result = await repository.GetStatusOverviewAsync();
        return Ok(ApiResponse<IEnumerable<GenusPulse.Application.MeterInstallation.DTOs.MeterTrackerStatusCountDto>>.Ok(result));
    }
}
