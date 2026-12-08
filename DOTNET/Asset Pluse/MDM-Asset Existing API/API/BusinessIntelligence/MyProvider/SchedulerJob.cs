using BusinessIntelligence.MyProvider.Data.Assets;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.DTOs.Request;
using Quartz;
using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider;

[DisallowConcurrentExecution]
public class SchedulerJob : IJob
{
    private readonly IHttpClientFactory _httpClientFactory;

    private readonly IOptions<SchedulerApiUrl> _options;

    private readonly NSCConfiguration _sysConfiguration;

    public SchedulerJob(
        IHttpClientFactory httpClientFactory,
        IOptions<SchedulerApiUrl> options,
        IOptions<NSCConfiguration> sysConfiguration)
    {
        _httpClientFactory = httpClientFactory;

        _options = options;

        _sysConfiguration = sysConfiguration.Value;
    }

    public async Task Execute(
        IJobExecutionContext context)
    {
        try
        {
            Console.WriteLine(
                $"Scheduler Started : {DateTime.Now}");

            if (IsAllowedAMISPCode(
                _sysConfiguration.AMISPCode))
            {
                await HitSaveCsvApi();

                await HitSaveSMCsvApi();
            }

            Console.WriteLine(
                $"Scheduler Completed : {DateTime.Now}");
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"Scheduler Exception : {ex}");
        }
    }

    private bool IsAllowedAMISPCode(
        string amispCode)
    {
        var allowedCodes =
            new[]
            {
                "DV02",
                "KE01",
                "PU03"
            };

        return allowedCodes.Contains(amispCode);
    }

    private async Task HitSaveCsvApi()
    {
        var client =
            _httpClientFactory.CreateClient();

        try
        {
            var url =
                _options.Value.AssetURL +
                "/api/AssetMgmt/Sync/MIDataShare/ExportCSV";

            Console.WriteLine(
                $"CSV Export Started : {DateTime.Now}");

            var response =
                await client.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine(
                    $"CSV Export Success : {DateTime.Now}");
            }
            else
            {
                var error =
                    await response.Content
                        .ReadAsStringAsync();

                Console.WriteLine(
                    $"CSV Export Failed : {response.StatusCode}");

                Console.WriteLine(error);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"CSV Export Exception : {ex}");
        }
    }

    private async Task HitSaveSMCsvApi()
    {
        var client =
            _httpClientFactory.CreateClient();

        try
        {
            var url =
                _options.Value.AssetURL +
                "/api/AssetMgmt/SyncSM/MIDataShare/ExportCSV";

            Console.WriteLine(
                $"SM CSV Export Started : {DateTime.Now}");

            var response =
                await client.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine(
                    $"SM CSV Export Success : {DateTime.Now}");
            }
            else
            {
                var error =
                    await response.Content
                        .ReadAsStringAsync();

                Console.WriteLine(
                    $"SM CSV Export Failed : {response.StatusCode}");

                Console.WriteLine(error);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(
                $"SM CSV Export Exception : {ex}");
        }
    }
}