using GenusPulse.Application.MeterInstallation.Commands;
using GenusPulse.Application.MeterInstallation.DTOs;
using GenusPulse.Application.MeterInstallation.Queries;
using GenusPulse.SharedKernel.Models;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/v1/mi")]
[Authorize]
public class MeterInstallationController(IMediator mediator) : ControllerBase
{
    /// <summary>GET /api/v1/mi/records — search with all filters + pagination</summary>
    [HttpGet("records")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> Search([FromQuery] MiSearchRequest request)
    {
        var result = await mediator.Send(new SearchMiQuery(request));
        return Ok(new
        {
            data = new
            {
                type = "mi_record_collection",
                attributes = new
                {
                    totalCount = result.TotalCount,
                    page       = result.Page,
                    pageSize   = result.PageSize,
                    rows       = result.Items
                }
            }
        });
    }

    /// <summary>GET /api/v1/mi/records/{id} — full detail for drawer</summary>
    [HttpGet("records/{id}")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetDetail(string id)
    {
        var result = await mediator.Send(new GetMiDetailQuery(id));
        return Ok(new { data = new { type = "mi_record", attributes = result } });
    }

    /// <summary>GET /api/v1/mi/records/{id}/sync-status — 4×5 sync matrix</summary>
    [HttpGet("records/{id}/sync-status")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetSyncMatrix(string id)
    {
        var result = await mediator.Send(new GetSyncMatrixQuery(id));
        return Ok(new { data = new { type = "sync_matrix", attributes = result } });
    }

    /// <summary>POST /api/v1/mi/records/{id}/sync-status/retry — retry one cell</summary>
    [HttpPost("records/{id}/sync-status/retry")]
    [Authorize(Policy = "metertracker:execute")]
    public async Task<IActionResult> Retry(string id, [FromBody] RetryRequestEnvelope body)
    {
        var username = User.FindFirst(ClaimTypes.Name)?.Value ?? "system";
        var result = await mediator.Send(new RetrySyncCommand(
            id,
            body.Data.Attributes.TargetSystem,
            body.Data.Attributes.Operation,
            username));
        return Accepted(new { data = new { type = "retry_result", attributes = result } });
    }

    /// <summary>GET /api/v1/mi/records/{id}/payload — request + response payloads</summary>
    [HttpGet("records/{id}/payload")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetPayload(string id)
    {
        var result = await mediator.Send(new GetPayloadQuery(id));
        return Ok(new { data = new { type = "payload_collection", attributes = result } });
    }

    /// <summary>GET /api/v1/mi/dashboard — lifecycle + sync KPI counts</summary>
    [HttpGet("dashboard")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetDashboard()
    {
        var result = await mediator.Send(new GetMiDashboardQuery());
        return Ok(ApiResponse<DashboardSummaryDto>.Ok(result));
    }

    /// <summary>GET /api/v1/mi/hierarchy?level=zone&parentValue= — cascading hierarchy nodes</summary>
    [HttpGet("hierarchy")]
    [Authorize(Policy = "metertracker:read")]
    public async Task<IActionResult> GetHierarchy([FromQuery] string level, [FromQuery] string? parentValue)
    {
        var result = await mediator.Send(new GetHierarchyNodesQuery(level, parentValue));
        return Ok(ApiResponse<IEnumerable<HierarchyNodeDto>>.Ok(result));
    }
}

// ── Request envelope models ──────────────────────────────────
public record RetryRequestEnvelope(RetryDataWrapper Data);
public record RetryDataWrapper(RetryAttributesWrapper Attributes);
public record RetryAttributesWrapper(string TargetSystem, string Operation);
