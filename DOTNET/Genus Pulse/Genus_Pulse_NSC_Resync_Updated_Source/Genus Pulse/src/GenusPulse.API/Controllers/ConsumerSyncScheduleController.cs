using System.Globalization;
using System.Security.Claims;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.Reports;
using GenusPulse.Infrastructure.Persistence;
using GenusPulse.API.Scheduling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GenusPulse.API.Controllers;

[ApiController]
[Route("api/reports/consumer-sync-schedule")]
[Authorize(Policy = "reports:schedule")]
public sealed class ConsumerSyncScheduleController(
    IConsumerSyncScheduleRepository scheduleRepository,
    DatabaseProfileContext profileContext,
    ConsumerSyncScheduleManager scheduleManager) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var config = await scheduleRepository.GetAsync(
            GetProfileId(),
            cancellationToken);

        return Ok(new
        {
            data = config is null
                ? null
                : ToStatus(config)
        });
    }

    [HttpPut]
    public async Task<IActionResult> Save(
        [FromBody] ConsumerSyncScheduleRequest request,
        CancellationToken cancellationToken)
    {
        var scheduleType = request.ScheduleType?.Trim().ToLowerInvariant();
        if (scheduleType is not ("interval" or "daily" or "monthly"))
            return BadRequest(new { message = "Choose an interval, daily, or monthly schedule." });

        if (string.IsNullOrWhiteSpace(request.TimeZoneId))
            return BadRequest(new { message = "Choose a valid time zone." });

        var runAt = default(TimeOnly);
        if (scheduleType is "daily" or "monthly" &&
            !TimeOnly.TryParseExact(
                request.RunAtLocalTime,
                "HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out runAt))
        {
            return BadRequest(new { message = "Choose a valid run time." });
        }

        if (scheduleType == "interval" &&
            (request.ScheduleInterval < 1 || request.ScheduleInterval > 10000))
            return BadRequest(new { message = "The repeat interval must be between 1 and 10,000." });

        var intervalUnit = request.IntervalUnit?.Trim().ToLowerInvariant();
        if (scheduleType == "interval" && intervalUnit is not ("minutes" or "hours"))
            return BadRequest(new { message = "Choose minutes or hours for the repeat interval." });

        if (scheduleType == "monthly" &&
            (request.MonthlyDay is < 0 or > 28))
            return BadRequest(new { message = "Choose a day from 1 to 28, or the last day of the month." });

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(request.TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return BadRequest(new { message = "Choose a valid time zone." });
        }
        catch (InvalidTimeZoneException)
        {
            return BadRequest(new { message = "Choose a valid time zone." });
        }

        var profileId = GetProfileId();
        var actorUserId = long.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var existing = await scheduleRepository.GetAsync(profileId, cancellationToken);
        var normalizedRequest = request with
        {
            ScheduleType = char.ToUpperInvariant(scheduleType[0]) + scheduleType[1..],
            IntervalUnit = intervalUnit == "hours" ? "Hours" : "Minutes",
            RunAtLocalTime = runAt.ToString("HH:mm", CultureInfo.InvariantCulture)
        };
        var config = await scheduleRepository.SaveAsync(
            profileId,
            normalizedRequest,
            actorUserId,
            cancellationToken);

        if (config is null)
            return StatusCode(500, new { message = "The schedule configuration could not be saved." });

        var queueInitialRun = config.Enabled &&
            (existing is not { Enabled: true } || existing.LastRunAtUtc is null);

        await scheduleManager.ApplyAsync(
            config,
            runImmediately: queueInitialRun,
            cancellationToken);

        return Ok(new
        {
            data = ToStatus(config),
            immediateRunQueued = queueInitialRun
        });
    }

    private string GetProfileId() =>
        profileContext.ProfileId
        ?? throw new InvalidOperationException("No database profile is selected for this request.");

    private static ConsumerSyncScheduleStatus ToStatus(ConsumerSyncScheduleConfig config) =>
        new(
            config.Enabled,
            config.ScheduleType,
            config.ScheduleInterval,
            config.IntervalUnit,
            config.MonthlyDay,
            config.RunAtLocalTime,
            config.TimeZoneId,
            config.LastRunAtUtc,
            config.LastRunStatus,
            config.LastAddedCount,
            config.LastAlreadyPresentCount,
            config.LastFailedCount,
            config.LastError);
}
