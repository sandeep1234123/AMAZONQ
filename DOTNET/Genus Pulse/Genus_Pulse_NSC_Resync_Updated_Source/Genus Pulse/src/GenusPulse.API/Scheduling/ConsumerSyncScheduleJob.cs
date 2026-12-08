using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Infrastructure.Persistence;
using Quartz;

namespace GenusPulse.API.Scheduling;

[DisallowConcurrentExecution]
public sealed class ConsumerSyncScheduleJob(
    IServiceScopeFactory scopeFactory,
    ILogger<ConsumerSyncScheduleJob> logger) : IJob
{
    private const int BatchSize = 50;

    public async Task Execute(IJobExecutionContext context)
    {
        var profileId = context.MergedJobDataMap.GetString("profileId")
            ?? throw new InvalidOperationException("The scheduled database profile is missing.");

        await using var scope = scopeFactory.CreateAsyncScope();
        var profileContext = scope.ServiceProvider.GetRequiredService<DatabaseProfileContext>();
        profileContext.Select(profileId);

        var scheduleRepository =
            scope.ServiceProvider.GetRequiredService<IConsumerSyncScheduleRepository>();
        var consumerRepository =
            scope.ServiceProvider.GetRequiredService<IConsumerExceptionRepository>();
        var runAtUtc = DateTime.UtcNow;
        var added = 0;
        var alreadyPresent = 0;
        var failed = 0;

        try
        {
            var schedule = await scheduleRepository.GetAsync(
                profileId,
                context.CancellationToken);
            if (schedule is not { Enabled: true })
                return;

            await scheduleRepository.RecordRunAsync(
                profileId,
                runAtUtc,
                "Running",
                added,
                alreadyPresent,
                failed,
                null,
                context.CancellationToken);

            var report = await consumerRepository.GetReportAsync(context.CancellationToken);
            var consumerNumbers = report.MissingConsumers
                .Select(consumer => consumer.ConsumerNumber)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            for (var offset = 0; offset < consumerNumbers.Length; offset += BatchSize)
            {
                var batch = consumerNumbers.Skip(offset).Take(BatchSize).ToArray();
                var result = await consumerRepository.SyncMissingAsync(
                    batch,
                    schedule.ActorUserId,
                    context.CancellationToken);
                added += result.AddedCount;
                alreadyPresent += result.AlreadyPresentCount;
                failed += result.FailedCount;
            }

            var status = failed == 0 ? "Succeeded" : "CompletedWithFailures";
            await scheduleRepository.RecordRunAsync(
                profileId,
                runAtUtc,
                status,
                added,
                alreadyPresent,
                failed,
                null,
                context.CancellationToken);

            logger.LogInformation(
                "Scheduled consumer sync finished for profile {ProfileId}: {Added} added, {AlreadyPresent} already present, {Failed} failed.",
                profileId,
                added,
                alreadyPresent,
                failed);
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            try
            {
                await scheduleRepository.RecordRunAsync(
                    profileId,
                    runAtUtc,
                    "Failed",
                    added,
                    alreadyPresent,
                    failed,
                    "The scheduled sync failed. Check the API logs for details.",
                    context.CancellationToken);
            }
            catch (Exception recordingException)
            {
                logger.LogError(
                    recordingException,
                    "Could not save the failed consumer sync result for profile {ProfileId}.",
                    profileId);
            }

            logger.LogError(
                exception,
                "Scheduled consumer sync failed for profile {ProfileId}.",
                profileId);
            throw new JobExecutionException(exception);
        }
    }
}
