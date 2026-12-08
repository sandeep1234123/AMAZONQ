using Microsoft.AspNetCore.Mvc;
using MediatR;
using Domain.Entities;
using Application.AuditLogs.Commands;
using Application.AuditLogs.Queries;

namespace UnitOfWorkApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuditController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var result = await _mediator.Send(new GetAllAuditLogsQuery());
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAuditLogCommand cmd)
    {
        var created = await _mediator.Send(cmd);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }
}
