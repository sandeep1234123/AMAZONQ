using System.Security.Claims;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

/// <summary>Provides guarded bulk data update upload, validation, execution, audit, and rollback operations.</summary>
[ApiController]
[Route("api/bulk-update")]
[Authorize]
public sealed class BulkUpdateController(
    IBulkUpdateRepository repository,
    DatabaseProfileCatalog profileCatalog) : ControllerBase
{
    [HttpGet("types")]
    [Authorize(Policy = "bulkupdate:read")]
    [ProducesResponseType(typeof(IReadOnlyList<BulkUpdateTypeResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTypes(CancellationToken cancellationToken)
    {
        var types = await repository.GetTypesAsync(cancellationToken);
        return Ok(new { data = types });
    }

    [HttpGet("seeds")]
    [Authorize(Policy = "bulkupdate:read")]
    public IActionResult GetSeeds()
    {
        var seeds = profileCatalog.GetProfiles()
            .Select(profile =>
            {
                var hasMdms = profileCatalog.TryGetConnectionString(profile.Id, "MDMS", out _);
                var hasConsumer = profileCatalog.TryGetConnectionString(profile.Id, "Consumer", out _);
                return new
                {
                    profile.Id,
                    profile.ProjectName,
                    profile.TargetEnvironment,
                    IsConfigured = profile.IsConfigured && hasMdms,
                    HasConsumerDatabase = hasConsumer
                };
            })
            .ToArray();
        return Ok(new { data = seeds });
    }

    /// <summary>Uploads an XLS, XLSX, or CSV data file for staging.</summary>
    [HttpPost("upload")]
    [Authorize(Policy = "bulkupdate:upload")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(100_000_000)]
    [ProducesResponseType(typeof(BulkUpdateBatchResponse), StatusCodes.Status201Created)]
    public async Task<IActionResult> Upload(
        IFormFile? file,
        [FromForm] string? updateTypeId,
        [FromForm] string? matchType,
        [FromForm] string[]? targetProfileIds,
        [FromForm] int batchSize = 1000,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Choose a non-empty XLS, XLSX, or CSV file." });
        if (string.IsNullOrWhiteSpace(updateTypeId))
            return BadRequest(new { message = "Choose an update type." });
        if (targetProfileIds is null || targetProfileIds.Length == 0)
            return BadRequest(new { message = "Choose at least one database seed." });

        try
        {
            var targets = targetProfileIds.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (var profileId in targets)
            {
                if (!profileCatalog.TryGetProfile(profileId, out var profile) ||
                    !profileCatalog.TryGetConnectionString(profileId, "MDMS", out _))
                    return BadRequest(new { message = $"Database seed '{profileId}' is not configured for MDMS updates." });

                if (string.Equals(updateTypeId, "kno", StringComparison.OrdinalIgnoreCase) &&
                    !profileCatalog.TryGetConnectionString(profileId, "Consumer", out _))
                    return BadRequest(new { message = $"Database seed '{profileId}' has no configured Consumer connection." });
            }

            var actor = GetActor();
            await using var stream = file.OpenReadStream();
            var batch = await repository.UploadAsync(
                stream,
                file.FileName,
                updateTypeId.Trim(),
                matchType,
                targets,
                batchSize,
                GetActorId(),
                actor,
                cancellationToken);
            return CreatedAtAction(
                nameof(GetStatus),
                new { batchId = batch.BatchId },
                new { data = batch });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("validate")]
    [Authorize(Policy = "bulkupdate:upload")]
    public async Task<IActionResult> Validate(
        [FromBody] BulkUpdateBatchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await repository.ValidateAsync(request.BatchId, cancellationToken);
            return result is null ? NotFound() : Ok(new { data = result });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("execute")]
    [Authorize(Policy = "bulkupdate:execute")]
    public async Task<IActionResult> Execute(
        [FromBody] BulkUpdateBatchRequest request,
        CancellationToken cancellationToken)
    {
        var current = await repository.GetStatusAsync(request.BatchId, cancellationToken);
        if (current is null)
            return NotFound();
        if (current.TargetProfiles.Any(IsProductionProfile) && !User.IsInRole("Administrator"))
            return Forbid();

        try
        {
            var result = await repository.ExecuteAsync(request.BatchId, GetActor(), cancellationToken);
            return result is null ? NotFound() : Ok(new { data = result });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("status/{batchId:guid}")]
    [Authorize(Policy = "bulkupdate:read")]
    public async Task<IActionResult> GetStatus(
        Guid batchId,
        CancellationToken cancellationToken)
    {
        var result = await repository.GetStatusAsync(batchId, cancellationToken);
        return result is null ? NotFound() : Ok(new { data = result });
    }

    [HttpGet("audit")]
    [Authorize(Policy = "bulkupdate:read")]
    public async Task<IActionResult> GetAudit(
        [FromQuery] Guid? batchId,
        [FromQuery] string? profileId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || pageSize is < 1 or > 200)
            return BadRequest(new { message = "Page must be positive and page size must be between 1 and 200." });
        var result = await repository.GetAuditAsync(
            batchId, profileId, status, page, pageSize, cancellationToken);
        return Ok(new { data = result });
    }

    [HttpGet("template")]
    [Authorize(Policy = "bulkupdate:read")]
    [Produces("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")]
    public async Task<IActionResult> GetTemplate(CancellationToken cancellationToken)
    {
        var file = await repository.GetTemplateAsync(cancellationToken);
        return File(
            file,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Bulk_Data_Update_Template.xlsx");
    }

    [HttpGet("report/{batchId:guid}/{reportType}/{format}")]
    [Authorize(Policy = "bulkupdate:read")]
    public async Task<IActionResult> ExportReport(
        Guid batchId,
        string reportType,
        string format,
        CancellationToken cancellationToken)
    {
        try
        {
            var file = await repository.ExportReportAsync(
                batchId, reportType, format.ToLowerInvariant(), cancellationToken);
            var contentType = format.Equals("csv", StringComparison.OrdinalIgnoreCase)
                ? "text/csv; charset=utf-8"
                : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            return File(file, contentType, $"Bulk_Update_{reportType}_{batchId}.{format}");
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("rollback")]
    [Authorize(Policy = "bulkupdate:rollback")]
    public async Task<IActionResult> Rollback(
        [FromBody] BulkUpdateBatchRequest request,
        CancellationToken cancellationToken)
    {
        var current = await repository.GetStatusAsync(request.BatchId, cancellationToken);
        if (current is null)
            return NotFound();
        if (current.TargetProfiles.Any(IsProductionProfile) && !User.IsInRole("Administrator"))
            return Forbid();

        try
        {
            var result = await repository.RollbackAsync(request.BatchId, GetActor(), cancellationToken);
            return result is null ? NotFound() : Ok(new { data = result });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    private bool IsProductionProfile(string profileId) =>
        profileCatalog.TryGetProfile(profileId, out var profile) &&
        profile.TargetEnvironment.Contains("prod", StringComparison.OrdinalIgnoreCase);

    private long? GetActorId() =>
        long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private string GetActor() =>
        User.FindFirstValue(ClaimTypes.Name) ??
        User.FindFirstValue("preferred_username") ??
        User.Identity?.Name ??
        "unknown";
}

/// <summary>Identifies a staged batch for validation, execution, or rollback.</summary>
public sealed record BulkUpdateBatchRequest(Guid BatchId);
