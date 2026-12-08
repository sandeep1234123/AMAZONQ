using Genus.MDM.RCDC.Scheduler.Services.Contracts;
using Microsoft.Extensions.Logging;
using Quartz;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.ODR.Controller.ScheduleJob;

// [DisallowConcurrentExecution] stops a slow tick from overlapping the next one in this process;
// the advisory lock in the claim SQL covers multiple instances.
[DisallowConcurrentExecution]
public sealed class DisconnectPublishJob : IJob
{
    private readonly IRcDcJobManager _manager;
    private readonly ILogger<DisconnectPublishJob> _logger;
    public DisconnectPublishJob(IRcDcJobManager manager, ILogger<DisconnectPublishJob> logger) { _manager = manager; _logger = logger; }

    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            var result = await _manager.PublishDisconnectionJobs(context.CancellationToken);
            _logger.LogDebug("Disconnect publish tick result {Result}", result);
        }
        catch (OperationCanceledException) { _logger.LogWarning("Disconnect publish cancelled (shutdown)"); }
        catch (Exception ex) { _logger.LogError(ex, "Disconnect publish tick failed"); }
    }
}

[DisallowConcurrentExecution]
public sealed class ReconnectPublishJob : IJob
{
    private readonly IRcDcJobManager _manager;
    private readonly ILogger<ReconnectPublishJob> _logger;
    public ReconnectPublishJob(IRcDcJobManager manager, ILogger<ReconnectPublishJob> logger) { _manager = manager; _logger = logger; }

    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            var result = await _manager.PublishReconnectJobs(context.CancellationToken);
            _logger.LogDebug("Reconnect publish tick result {Result}", result);
        }
        catch (OperationCanceledException) { _logger.LogWarning("Reconnect publish cancelled (shutdown)"); }
        catch (Exception ex) { _logger.LogError(ex, "Reconnect publish tick failed"); }
    }
}

[DisallowConcurrentExecution]
public sealed class RetryPublishJob : IJob
{
    private readonly IRcDcJobManager _manager;
    private readonly ILogger<RetryPublishJob> _logger;
    public RetryPublishJob(IRcDcJobManager manager, ILogger<RetryPublishJob> logger) { _manager = manager; _logger = logger; }

    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            var result = await _manager.RetryFailedPublishes(context.CancellationToken);
            _logger.LogDebug("Retry tick result {Result}", result);
        }
        catch (OperationCanceledException) { _logger.LogWarning("Retry cancelled (shutdown)"); }
        catch (Exception ex) { _logger.LogError(ex, "Retry tick failed"); }
    }
}

