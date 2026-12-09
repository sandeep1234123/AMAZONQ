using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.Reports;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Quartz;

namespace GenusPulse.API.Scheduling;

public sealed class ConsumerSyncScheduleManager(
    ISchedulerFactory schedulerFactory,
    IServiceScopeFactory scopeFactory,
    IHostApplicationLifetime applicationLifetime,
    ILogger<ConsumerSyncScheduleManager> logger) : BackgroundService
{
    private readonly SemaphoreSlim _schedulerLock = new(1, 1);
    private IScheduler? _scheduler;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            var applicationStarted = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            using var startedRegistration = applicationLifetime.ApplicationStarted.Register(
                () => applicationStarted.TrySetResult(true));
            await applicationStarted.Task.WaitAsync(stoppingToken);

            _scheduler = await schedulerFactory.GetScheduler(stoppingToken);
            await using var scope = scopeFactory.CreateAsyncScope();
            var scheduleRepository =
                scope.ServiceProvider.GetRequiredService<IConsumerSyncScheduleRepository>();
            var schedules = await scheduleRepository.GetEnabledSchedulesAsync(stoppingToken);

            foreach (var schedule in schedules)
            {
                try
                {
                    await ApplyAsync(schedule, runImmediately: false, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Could not restore the consumer sync schedule for profile {ProfileId}.",
                        schedule.ProfileId);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Could not restore consumer sync schedules during startup.");
        }
    }

    public async Task ApplyAsync(
        ConsumerSyncScheduleConfig config,
        bool runImmediately,
        CancellationToken cancellationToken)
    {
        var scheduler = _scheduler ?? await schedulerFactory.GetScheduler(cancellationToken);
        var jobKey = GetJobKey(config.ProfileId);
        var triggerKey = GetTriggerKey(config.ProfileId);

        await _schedulerLock.WaitAsync(cancellationToken);
        try
        {
            if (await scheduler.CheckExists(jobKey, cancellationToken))
                await scheduler.DeleteJob(jobKey, cancellationToken);

            if (!config.Enabled)
                return;

            var job = JobBuilder.Create<ConsumerSyncScheduleJob>()
                .WithIdentity(jobKey)
                .UsingJobData("profileId", config.ProfileId)
                .Build();
            var triggerBuilder = TriggerBuilder.Create()
                .WithIdentity(triggerKey)
                .ForJob(jobKey);
            ITrigger trigger;

            if (string.Equals(config.ScheduleType, "Interval", StringComparison.OrdinalIgnoreCase))
            {
                var interval = string.Equals(
                    config.IntervalUnit,
                    "Hours",
                    StringComparison.OrdinalIgnoreCase)
                    ? TimeSpan.FromHours(config.ScheduleInterval)
                    : TimeSpan.FromMinutes(config.ScheduleInterval);

                trigger = triggerBuilder
                    .StartAt(DateTimeOffset.UtcNow.Add(interval))
                    .WithSimpleSchedule(schedule => schedule
                        .WithInterval(interval)
                        .RepeatForever())
                    .Build();
            }
            else
            {
                if (!TimeOnly.TryParseExact(
                        config.RunAtLocalTime,
                        "HH:mm",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None,
                        out var runAt))
                {
                    throw new InvalidOperationException(
                        $"The configured run time '{config.RunAtLocalTime}' is invalid.");
                }

                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(config.TimeZoneId);
                var cronExpression = string.Equals(
                    config.ScheduleType,
                    "Monthly",
                    StringComparison.OrdinalIgnoreCase)
                    ? $"0 {runAt.Minute} {runAt.Hour} {(config.MonthlyDay == 0 ? "L" : config.MonthlyDay)} * ?"
                    : $"0 {runAt.Minute} {runAt.Hour} * * ?";

                trigger = triggerBuilder
                    .WithSchedule(CronScheduleBuilder
                        .CronSchedule(cronExpression)
                        .InTimeZone(timeZone))
                    .Build();
            }

            await scheduler.ScheduleJob(job, trigger, cancellationToken);
            if (runImmediately)
            {
                await scheduler.TriggerJob(jobKey, cancellationToken);
                logger.LogInformation(
                    "Queued an immediate consumer sync for database profile {ProfileId}.",
                    config.ProfileId);
            }
        }
        finally
        {
            _schedulerLock.Release();
        }
    }

    private static JobKey GetJobKey(string profileId) =>
        new($"consumer-sync-{profileId}", "consumer-sync");

    private static TriggerKey GetTriggerKey(string profileId) =>
        new($"consumer-sync-daily-{profileId}", "consumer-sync");
}
