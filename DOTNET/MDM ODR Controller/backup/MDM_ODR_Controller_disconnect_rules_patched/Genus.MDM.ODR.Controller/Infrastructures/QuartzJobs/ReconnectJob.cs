using System;
using System.Threading.Tasks;
using Genus.MDM.RCDC.Scheduler.Configs;
using Genus.MDM.RCDC.Scheduler.Services.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Genus.MDM.RCDC.Scheduler.Infrastructures.QuartzJobs
{
    [DisallowConcurrentExecution()]
    public class ReconnectJob : IJob
    {
        private readonly ODRJobConfig _odrJobConfig;
        private readonly ILogger<ReconnectJob> _logger;
        private readonly IRcDcJobManager _jobManager;

        public ReconnectJob(ILogger<ReconnectJob> logger,
            IRcDcJobManager jobManager)
        {
            this._logger = logger;
            this._jobManager = jobManager;
        }
        public async Task Execute(IJobExecutionContext context)
        {
           

            // Retrieve the cancellation token from the Quartz execution context
            var stoppingToken = context.CancellationToken;

            try
            {
                // Call the StartConsuming method with the cancellation token and await it
                var result = await _jobManager.PublishReconnectJobs(stoppingToken);
                // Log or perform actions after successful completion
                Console.WriteLine($"Reconnect Job :: COMPLETED:: {result}");
            }
            catch (OperationCanceledException oe)
            {
                // Handle the cancellation (optional logging or cleanup if needed)
                _logger.LogError($"Reconnect Job :: Job execution was canceled. Details :: {oe.Message} | {oe.InnerException} | {oe.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Reconnect Job :: An error occurred: {ex.Message}| {ex.InnerException} | {ex.StackTrace}");
            }
        }
    }
}
