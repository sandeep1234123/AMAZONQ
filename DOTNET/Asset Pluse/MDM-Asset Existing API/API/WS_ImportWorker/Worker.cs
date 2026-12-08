using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace WS_ImportWorker
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private HttpClient client; 
        private readonly SysConfiguration sysConfiguration;

        public Worker(IOptions<SysConfiguration> sysConfiguration, ILogger<Worker> logger)
        {
            _logger = logger;
            this.sysConfiguration = sysConfiguration.Value;
        }

        public override Task StartAsync(CancellationToken cancellationToken)
        {
            client = new HttpClient();
            return base.StartAsync(cancellationToken);
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            client.Dispose();
            return base.StopAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Worker running at -1 : {time}", DateTimeOffset.Now);

                try
                {
                    //service.ImportAssetDataService();

                    var response = await client.PostAsync($"{sysConfiguration.AssetAPIUrl}api/AssetMgmt/BulkImport/Import", null);

                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation("Susccess", DateTimeOffset.Now);
                        string responseBody = await response.Content.ReadAsStringAsync();
                    }
                    else
                    {
                        _logger.LogInformation("Failed", DateTimeOffset.Now);
                    }

                    await Task.Delay(sysConfiguration.ImportServiceProcessTimeMS, stoppingToken);
                }
                catch
                {
                    _logger.LogInformation("Failed", DateTimeOffset.Now);
                    await Task.Delay(sysConfiguration.ImportServiceProcessTimeMS, stoppingToken);
                }

            }
        }
    }
}
