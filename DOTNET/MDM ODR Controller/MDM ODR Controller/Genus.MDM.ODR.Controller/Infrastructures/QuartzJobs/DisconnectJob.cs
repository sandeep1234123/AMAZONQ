using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Genus.MDM.RCDC.Scheduler.Configs;
using Genus.MDM.RCDC.Scheduler.Services.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Quartz;

namespace Genus.MDM.RCDC.Scheduler.Infrastructures.QuartzJobs
{
    [DisallowConcurrentExecution()]
    public class DisconnectJob : IJob
    {
        
        private readonly ILogger<DisconnectJob> _logger;
        private readonly IRcDcJobManager _rcdcJobManager;

        public DisconnectJob(  ILogger<DisconnectJob> logger,
            IRcDcJobManager rcdcJobManager)
        {
            
            this._logger = logger;
            this._rcdcJobManager = rcdcJobManager;
        }
        public async Task Execute(IJobExecutionContext context)
        {
           
            // Retrieve the cancellation token from the Quartz execution context
            var stoppingToken = context.CancellationToken;

            try
            {
                // Call the StartConsuming method with the cancellation token and await it
                var result = await _rcdcJobManager.PublishDisconnectionJobs(stoppingToken);
                // Log or perform actions after successful completion
                Console.WriteLine($"Disconnect PUBLISH. {result}");
            }
            catch (OperationCanceledException oe)
            {
                // Handle the cancellation (optional logging or cleanup if needed)
                _logger.LogError($"Disconnect PUBLISH :: Job execution was canceled. Details :: {oe.Message} | {oe.InnerException} | {oe.StackTrace}");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Disconnect PUBLISH :: An error occurred: {ex.Message}| {ex.InnerException} | {ex.StackTrace}");
            }
        }
    }
}
