using Application.Commands;
using Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ConsumersController : ControllerBase
{
    private readonly IMediator _mediator;

    public ConsumersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllConsumers()
    {
        var consumers = await _mediator.Send(new GetAllConsumersQuery());
        return Ok(consumers);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operation")]
    public async Task<IActionResult> CreateConsumer([FromBody] CreateConsumerCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateConsumer), new { id }, new { id });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Operation")]
    public async Task<IActionResult> UpdateConsumer(Guid id, [FromBody] UpdateConsumerCommand command)
    {
        command.Id = id;
        var result = await _mediator.Send(command);
        return result ? Ok() : NotFound();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteConsumer(Guid id, [FromQuery] string userId = "system")
    {
        var command = new DeleteConsumerCommand { Id = id, UserId = userId };
        var result = await _mediator.Send(command);
        return result ? Ok() : NotFound();
    }
}
