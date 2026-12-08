using Application.Commands;
using Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MetersController : ControllerBase
{
    private readonly IMediator _mediator;

    public MetersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllMeters()
    {
        var meters = await _mediator.Send(new GetAllMetersQuery());
        return Ok(meters);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operation")]
    public async Task<IActionResult> CreateMeter([FromBody] CreateMeterCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateMeter), new { id }, new { id });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Operation")]
    public async Task<IActionResult> UpdateMeter(Guid id, [FromBody] UpdateMeterCommand command)
    {
        command.Id = id;
        var result = await _mediator.Send(command);
        return result ? Ok() : NotFound();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteMeter(Guid id, [FromQuery] string userId = "system")
    {
        var command = new DeleteMeterCommand { Id = id, UserId = userId };
        var result = await _mediator.Send(command);
        return result ? Ok() : NotFound();
    }
}
