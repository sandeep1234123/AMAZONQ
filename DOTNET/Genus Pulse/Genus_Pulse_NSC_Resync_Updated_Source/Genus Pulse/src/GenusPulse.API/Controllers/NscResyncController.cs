using System.Security.Claims;
using GenusPulse.Application.NscResync;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/nsc-resync")]
[Authorize]
public sealed class NscResyncController(IMediator mediator) : ControllerBase
{
    [HttpPost("search")]
    [Authorize(Policy = "nsc:resync:read")]
    public async Task<IActionResult> Search([FromBody] NscApplicationIdsRequest request, CancellationToken cancellationToken)
    {
        var rows = await mediator.Send(new SearchNscApplicationsQuery(request.ApplicationIds ?? Array.Empty<string>()), cancellationToken);
        return Ok(new { data = new { items = rows, totalCount = rows.Count } });
    }

    [HttpPost("repush")]
    [Authorize(Policy = "nsc:resync:execute")]
    public async Task<IActionResult> Repush([FromBody] NscApplicationIdsRequest request, CancellationToken cancellationToken)
    {
        var actor = User.FindFirst(ClaimTypes.Name)?.Value
            ?? User.FindFirst("preferred_username")?.Value
            ?? User.Identity?.Name
            ?? "unknown";
        var result = await mediator.Send(new RepushNscApplicationsCommand(request.ApplicationIds ?? Array.Empty<string>(), actor), cancellationToken);
        return Ok(new { data = result, message = "NSC records marked for WFM resynchronization. Downstream WFM delivery is asynchronous and must be confirmed by the integration worker." });
    }
}

public sealed record NscApplicationIdsRequest(IReadOnlyCollection<string>? ApplicationIds);
