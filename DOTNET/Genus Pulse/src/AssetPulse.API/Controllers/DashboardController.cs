using AssetPulse.Application.Dashboard.Queries;
using AssetPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetPulse.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController(IMediator mediator) : ControllerBase
{
    [HttpGet("summary")]
    [Authorize(Policy = "dashboard:read")]
    public async Task<IActionResult> GetSummary()
    {
        var result = await mediator.Send(new GetDashboardSummaryQuery());
        return Ok(ApiResponse<object>.Ok(result));
    }
}
