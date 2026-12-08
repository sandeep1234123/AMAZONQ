using Application.Commands;
using Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class InstallationsController : ControllerBase
{
    private readonly IMediator _mediator;

    public InstallationsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllInstallations()
    {
        var installations = await _mediator.Send(new GetAllInstallationsQuery());
        return Ok(installations);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operation")]
    public async Task<IActionResult> InstallMeter([FromBody] InstallMeterCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(InstallMeter), new { id }, new { id });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteInstallation(Guid id, [FromQuery] string userId = "system")
    {
        var command = new DeleteInstallationCommand { Id = id, UserId = userId };
        var result = await _mediator.Send(command);
        return result ? Ok() : NotFound();
    }
}
