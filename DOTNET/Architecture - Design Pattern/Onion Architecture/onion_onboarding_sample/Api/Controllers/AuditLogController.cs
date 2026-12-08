using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace Api.Controllers;


[ApiController]
[Route("api/[controller]")]
public class AuditLogController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuditLogController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var result = await _mediator.Send(new GetAllAuditLogsQuery());
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var result = await _mediator.Send(new GetAuditLogByIdQuery(id));
        return result == null ? NotFound() : Ok(result);
    }

    [HttpGet("filter")]
    public async Task<IActionResult> Filter(
        [FromQuery] string? tableName,
        [FromQuery] string? action,
        [FromQuery] string? userId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var result = await _mediator.Send(new FilterAuditLogsQuery(
            tableName, action, userId, fromDate, toDate
        ));

        return Ok(result);
    }
}