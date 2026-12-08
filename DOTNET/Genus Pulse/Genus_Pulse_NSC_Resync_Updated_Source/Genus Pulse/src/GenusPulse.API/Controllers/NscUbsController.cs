
using System.Security.Claims;
using GenusPulse.Application.NscUbsRepush;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/nsc-ubs")]
[Authorize]
public sealed class NscUbsController(IMediator mediator)
    : ControllerBase
{
    [HttpPost("search")]
    [Authorize(Policy = "nsc:ubs:read")]
    public async Task<IActionResult> Search(
        [FromBody] NscUbsRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new SearchNscUbsQuery(
                request.Values ?? Array.Empty<string>(),
                request.SearchType),
            cancellationToken);

        return Ok(new
        {
            data = new
            {
                items = result,
                totalCount = result.Count
            }
        });
    }

    [HttpPost("repush")]
    [Authorize(Policy = "nsc:ubs:execute")]
    public async Task<IActionResult> Repush(
        [FromBody] NscUbsRequest request,
        CancellationToken cancellationToken)
    {
        var actor =
            User.FindFirst(ClaimTypes.Name)?.Value ??
            User.FindFirst("preferred_username")?.Value ??
            User.Identity?.Name ??
            "unknown";

        var result = await mediator.Send(
            new RepushNscUbsCommand(
                request.Values ?? Array.Empty<string>(),
                request.SearchType,
                actor),
            cancellationToken);

        return Ok(new
        {
            data = result,
            message = "UBS synchronization fields have been reset."
        });
    }
}

public sealed record NscUbsRequest(
    IReadOnlyCollection<string>? Values,
    NscUbsSearchType SearchType);
