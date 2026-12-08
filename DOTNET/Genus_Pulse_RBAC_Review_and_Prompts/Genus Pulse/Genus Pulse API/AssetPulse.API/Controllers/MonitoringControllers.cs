using GenusPulse.Application.Health.Queries;
using GenusPulse.Application.Scheduler.Queries;
using GenusPulse.Application.Performance.Queries;
using GenusPulse.Application.Audit.Queries;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/health")]
[Authorize]
public class HealthController(IMediator mediator) : ControllerBase
{
    [HttpGet("api-status")]
    public async Task<IActionResult> GetApiHealth()
    {
        var result = await mediator.Send(new GetApiHealthQuery());
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("utility-status")]
    public async Task<IActionResult> GetUtilityStatus()
    {
        var result = await mediator.Send(new GetUtilityStatusQuery());
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("infrastructure")]
    public async Task<IActionResult> GetInfrastructure()
    {
        var result = await mediator.Send(new GetInfrastructureHealthQuery());
        return Ok(ApiResponse<object>.Ok(result));
    }
}

[ApiController]
[Route("api/scheduler")]
[Authorize]
public class SchedulerController(IMediator mediator) : ControllerBase
{
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var result = await mediator.Send(new GetSchedulerStatusQuery());
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] string? schedulerName,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetSchedulerHistoryQuery(schedulerName, from, to, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }
}

[ApiController]
[Route("api/performance")]
[Authorize]
public class PerformanceController(IMediator mediator) : ControllerBase
{
    [HttpGet("metrics")]
    public async Task<IActionResult> GetMetrics([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await mediator.Send(new GetApiMetricsQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today));
        return Ok(ApiResponse<object>.Ok(result));
    }

    [HttpGet("throughput")]
    public async Task<IActionResult> GetThroughput([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await mediator.Send(new GetThroughputQuery(
            from ?? DateTime.Today.AddDays(-30), to ?? DateTime.Today));
        return Ok(ApiResponse<object>.Ok(result));
    }
}

[ApiController]
[Route("api/audit")]
[Authorize]
public class AuditController(IMediator mediator) : ControllerBase
{
    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] string? module, [FromQuery] string? action,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetAuditLogsQuery(module, action, from, to, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }

    [HttpGet("errors")]
    public async Task<IActionResult> GetErrors([FromQuery] string? module, [FromQuery] string? severity,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await mediator.Send(new GetErrorLogsQuery(module, severity, from, to, page, pageSize));
        return Ok(ApiResponse<PagedResponse<object>>.Ok(result));
    }
}
