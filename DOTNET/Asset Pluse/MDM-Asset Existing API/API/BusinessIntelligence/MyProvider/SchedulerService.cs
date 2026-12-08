using BusinessIntelligence.Mapper;
using BusinessIntelligence.MyProvider.Data.Assets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
public class SchedulerService : BackgroundService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptions<SchedulerApiUrl> _options;
    private readonly NSCConfiguration sysConfiguration;
    private readonly IServiceScopeFactory _scopeFactory;
    //private readonly IMeterInstallationRepository repository;
    // FIXED START TIME
    private readonly TimeSpan fixedStartTime =
        new TimeSpan(18, 0, 0); // 18:00 PM

    public SchedulerService(IHttpClientFactory httpClientFactory,IOptions<SchedulerApiUrl> options , IOptions<NSCConfiguration> sysConfiguration, IServiceScopeFactory scopeFactory)
    {
        _httpClientFactory = httpClientFactory;
        _options = options;
        this.sysConfiguration = sysConfiguration.Value;
        _scopeFactory = scopeFactory;
    }
    public bool IsAllowedAMISPCode(string amispCode)
    {
        var allowedCodes = new List<string> { "DV02", "KE01", "PU03" };
        return allowedCodes.Contains(amispCode);
    }
    public bool IsAllowedAMISPCodeForRajasthan(string amispCode)
    {
        var allowedCodes = new List<string> { "JVVNL", "JdVVNL", "AVVNL" };
        return allowedCodes.Contains(amispCode);
    }

    public bool IsAllowedAMISPCodeForJBVNL(string amispCode)
    {
        var allowedCodes = new List<string> { "JBVNL" };
        return allowedCodes.Contains(amispCode);
    }

    public bool IsAllowedAMISPCodeForNFMS(string amispCode)
    {
        var allowedCodes = new List<string> { "CSPDCL", "JBVNL", "MSEDCL", "DV02", "KE01", "PU03" };
        return allowedCodes.Contains(amispCode);
    }
    public bool IsAllowedAMISPCodeWFM_MDM(string amispCode)
    {
        var allowedCodes = new List<string> { "DV02", "KE01", "PU03", "CSPDCL" };
        return allowedCodes.Contains(amispCode);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        //Initialize the intervals
        var csvExportInterval = TimeSpan.FromHours(_options.Value.ScheduleDailyHours);
        var csvSMExportInterval = TimeSpan.FromHours(_options.Value.ScheduleDailyHours);

        var csvMCOExportNonSm24Hr = TimeSpan.FromHours(_options.Value.ScheduleDailyHours);
        var csvMCOExportSm24Hr = TimeSpan.FromHours(_options.Value.ScheduleDailyHours);

        var bulkImportInterval = TimeSpan.FromMinutes(_options.Value.ScheduleDailyMinutes);
        //NFMS interval initialize
        var nfmsSyncInterval= TimeSpan.FromMinutes(_options.Value.ScheduleDailyMinutes);

        var nscSyncInterval = TimeSpan.FromHours(_options.Value.ScheduleDailyHours);

        var consumerOnboardingSyncInterval = TimeSpan.FromMinutes(_options.Value.ScheduleDailyMinutes);

        var InternalUpdateSyncInterval = TimeSpan.FromMinutes(_options.Value.ScheduleDailyMinutes);

        var WfmInitialSyncInterval = TimeSpan.FromMinutes(_options.Value.ScheduleDailyMinutes);
        
        var WfmknoUpdateSyncInterval = TimeSpan.FromMinutes(_options.Value.ScheduleDailyMinutes);

        var nextMdmSyncTime = DateTime.UtcNow;

        //Initialize the next run times
        var nextCsvExportTime = DateTime.UtcNow;
        var nextBulkImportTime = DateTime.UtcNow;
        //SM to SM
        var nextSMCsvExportTime = DateTime.UtcNow;
        var nextSMBulkImportTime = DateTime.UtcNow;
        var nextMcoHitNonsm = DateTime.UtcNow;
        var nextMcoHitsm = DateTime.UtcNow;
        //Current date assign
        var nextNFMSExportTime = DateTime.UtcNow;
        var nextNSCExportTime = DateTime.UtcNow;
        var nextConsumerOnboarding = DateTime.UtcNow;
        var nextInternalUpdate = DateTime.UtcNow;
        var nextWfmInitialSync = DateTime.UtcNow;
        var nextWfmknoUpdateSync = DateTime.UtcNow;
       
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            // Check if it's time to run the Bulk Import
            if (now >= nextBulkImportTime)
            {
                await HitBulkImportApi(stoppingToken);
                nextBulkImportTime = now.Add(bulkImportInterval);
            }
            // Check if it's time to run the CSV export

            //try 
            //{
            //    if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
            //    {
            //        if (now >= nextCsvExportTime)
            //        {
            //            await HitSaveCsvApi(stoppingToken);
            //            nextCsvExportTime = now.Add(csvExportInterval);
            //        }
            //    }
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine("Error occurred while exporting CSV:");
            //    Console.WriteLine(ex.Message);
            //    Console.WriteLine(ex.StackTrace);
            //}

            // Check if it's time to run the SM CSV export

            //try
            //{
            //    if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
            //    {
            //        if (now >= nextSMCsvExportTime)
            //        {
            //            await HitSaveSMCsvApi(stoppingToken);
            //            nextSMCsvExportTime = now.Add(csvSMExportInterval);
            //        }
            //    }
            //}
            //catch (Exception ex)
            //{
            //    Console.WriteLine("Error occurred while exporting SM CSV:");
            //    Console.WriteLine(ex.Message);
            //    Console.WriteLine(ex.StackTrace);
            //}

            try {
                // Check if it's time to run NSC Rety
                if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                {
                    if (now >= nextNSCExportTime)
                    {
                        await HitNSCRetyApi(stoppingToken);
                        nextCsvExportTime = now.Add(nscSyncInterval);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while NSC Rety:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                //NFMS Sync for all project
                if (IsAllowedAMISPCodeForNFMS(sysConfiguration.AMISPCode))
                {
                    if (now >= nextNFMSExportTime)
                    {
                        await HitNFMSSyncApi(stoppingToken);
                        nextNFMSExportTime = now.Add(nfmsSyncInterval);
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while NFMS:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                {
                    if (now >= nextMcoHitNonsm)
                    {
                        await HitSaveCsvMCOApi(stoppingToken);
                        nextMcoHitNonsm = now.Add(csvMCOExportNonSm24Hr);
                    }
                }
                
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while CSV MCO:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                {
                    if (now >= nextMcoHitsm)
                    {
                        await HitSaveSMCsvMCOApi(stoppingToken);
                        nextMcoHitsm = now.Add(csvMCOExportSm24Hr);
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while SM CSV MCO:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                {
                    if (now >= nextMcoHitNonsm)
                    {
                        await HitFetchCsvMCOApi(stoppingToken);
                        nextMcoHitNonsm = now.Add(csvMCOExportNonSm24Hr);
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while Fetch MCO API:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                {
                    if (now >= nextMcoHitNonsm)
                    {
                        await HitFetchCsvMCOApiSM(stoppingToken);
                        nextMcoHitNonsm = now.Add(csvMCOExportNonSm24Hr);
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while Fetch MCO CSV SM:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                if (IsAllowedAMISPCodeForJBVNL(sysConfiguration.AMISPCode))
                {
                    if (now >= nextConsumerOnboarding)
                    {
                        await HitConsumerOnboardingResponseRetyApi(stoppingToken);
                        nextConsumerOnboarding = now.Add(consumerOnboardingSyncInterval);
                    }
                }
            }
            catch
            {

            }
            try
            {
                if (IsAllowedAMISPCodeForJBVNL(sysConfiguration.AMISPCode))
                {
                    if (now >= nextInternalUpdate)
                    {
                        await HitCOnsumerAssetInternalupdateApi(stoppingToken);
                        nextInternalUpdate = now.Add(InternalUpdateSyncInterval);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while CO Internal Updates:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }

            try
            {
                if (IsAllowedAMISPCodeWFM_MDM(sysConfiguration.AMISPCode))
                {
                    if (now >= nextWfmInitialSync)
                    {
                        await HitWfmInitialSync(stoppingToken);
                        nextWfmInitialSync = now.Add(WfmInitialSyncInterval);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while CO Internal Updates:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            try
            {
                if (IsAllowedAMISPCode(sysConfiguration.AMISPCode))
                {
                    if (now >= nextWfmknoUpdateSync)
                    {
                        await HitWfmknoUpdateSync(stoppingToken);
                        nextWfmknoUpdateSync = now.Add(WfmknoUpdateSyncInterval);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error occurred while CO Internal Updates:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            //Wfm NSC Details sync
            try
            {
                if (IsAllowedAMISPCodeForRajasthan(sysConfiguration.AMISPCode))
                {
                    if (now >= nextMdmSyncTime)
                    {
                        await HitMdmDashboardApi(stoppingToken);
                        nextMdmSyncTime = now.AddHours(8);
                    }
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error MDM Sync:");
                Console.WriteLine(ex.Message);
                Console.WriteLine(ex.StackTrace);
            }

            // Wait for a short interval before checking again
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }

    private async Task HitSaveCsvMCOApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(_options.Value.AssetURL + "/api/AssetMgmt/MCOCorrectExcel", cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("CSV file export successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to export CSV file: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error hitting Save CSV API: {ex.Message}");
        }
    }
    private async Task HitSaveSMCsvMCOApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(_options.Value.AssetURL + "/api/AssetMgmt/MCOCorrectExcelSM", cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("CSV file export successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to export CSV file: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error hitting Save CSV API: {ex.Message}");
        }
    }

    private async Task HitFetchCsvMCOApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(_options.Value.AssetURL + "/api/AssetMgmt/MCOExcel", cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("CSV file export successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to export CSV file: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error hitting Save CSV API: {ex.Message}");
        }
    }
    private async Task HitFetchCsvMCOApiSM(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(_options.Value.AssetURL + "/api/AssetMgmt/MCOExcelSM", cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("CSV file export successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to export CSV file: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error hitting Save CSV API: {ex.Message}");
        }
    }
   
    private async Task HitNFMSSyncApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.PostAsync(
                $"{_options.Value.AssetURL}/api/Integration/Sync/NFMS",
                content: null,
                cancellationToken
            );

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("NFMS Sync file successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to NFMS Sync file: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error hitting Sync NFMS API: {ex.Message}");
        }
    }

    private async Task HitNSCRetyApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();

        try
        {
            // Get values from configuration
            var assetUrl = _options.Value.AssetURL;         // e.g. https://mdm.genuskesco.in/assetmanagement
            var targetUrl = sysConfiguration.NSCBaseUrl;    // e.g. http://10.101.1.2/WFMTORMS/NEWCONNECTION/MeterInstallation
            var appServiceKey = sysConfiguration.AppServiceKey;

            // Construct API endpoint — calls your controller directly
            var apiUrl = $"{assetUrl}/RetryFailedCommunication" +
                         $"?changeType=NSC" +
                         $"&targetUrl={Uri.EscapeDataString(targetUrl)}" +
                         $"&authType=appServiceKey" +
                         $"&authValue={Uri.EscapeDataString(appServiceKey)}";

            // Fire the controller POST (no body required)
            var response = await client.PostAsync(apiUrl, content: null, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("NSC Retry controller triggered successfully.");
            }
            else
            {
                var responseBody = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"NSC Retry controller call failed. Status: {response.StatusCode}, Response: {responseBody}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error calling NSC Retry controller: {ex.Message}");
        }
    }

    private async Task HitConsumerOnboardingResponseRetyApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.PostAsync(
                $"{_options.Value.AssetURL}/api/jbvvnl/Process/HandleRequestResponse",
                content: null,
                cancellationToken
            );

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Consumer Onboading Response successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to Consumer Onboarding Retry Response: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error Consumer Onboarding Retry Response: {ex.Message}");
        }
    }

    private async Task HitBulkImportApi(CancellationToken stoppingToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {

            HttpContent content = new StringContent("", Encoding.UTF8, "application/json");

            var response = await client.PostAsync(_options.Value.AssetURL + "/api/AssetMgmt/BulkImport/Import", content);

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Bulk Import Successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to upload Status Code({response.StatusCode})");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error hitting the Bulk Import API: {ex.Message}");
        }
    }

    private async Task HitCOnsumerAssetInternalupdateApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(
                $"{_options.Value.AssetURL}/api/Common/Parameter/ProcessGetAll",cancellationToken
            );

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Internal Updates Response successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to Internal updates  Response: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error Internal updates Retry Response: {ex.Message}");
        }
    }
    private async Task HitWfmInitialSync(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(
                $"{_options.Value.AssetURL}/api/Common/Parameter/ProcessWfmInitialsync", cancellationToken
            );

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("WfmInitialsync Updates Response successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to WfmInitialsync updates  Response: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error WfmInitialsync updates Retry Response: {ex.Message}");
        }
    }
    private async Task HitWfmknoUpdateSync(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();
        try
        {
            var response = await client.GetAsync(
                $"{_options.Value.AssetURL}/api/Common/Parameter/ProcessWfmknoUpdate", cancellationToken
            );

            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("WfmInitialsync Updates Response successfully.");
            }
            else
            {
                Console.WriteLine($"Failed to WfmInitialsync updates  Response: {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error WfmInitialsync updates Retry Response: {ex.Message}");
        }
    }

    private async Task HitMdmDashboardApi(CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient();

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider
                .GetRequiredService<IMeterInstallationRepository>();

            var config = await repository.GetMdmConfigAsync();
            if (config == null) return;

            var payload = new
            {
                gaaHierarchyType = config.GaaHierarchyType,
                hierarchyCode = config.HierarchyCode,
                dateFrom = config.DateFrom.ToString("yyyy-MM-dd"),
                dateTo = config.DateTo.ToString("yyyy-MM-dd"),
                getData = config.GetData
            };

            var json = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            );

            var response = await client.PostAsync(config.ApiUrl, json, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"MDM API failed: {response.StatusCode}");
                return;
            }

            var responseBody = await response.Content.ReadAsStringAsync();

            var result = JsonSerializer.Deserialize<WfmApiResponse>(
                responseBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            );

            if (result?.Success == true && result.Data?.Data != null)
            {
                foreach (var item in result.Data.Data)
                {
                    await repository.UpsertMdmRecord(item);
                }
            }

            Console.WriteLine("MDM Sync completed successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"MDM API error: {ex.Message}");
        }
    }
    //private async Task HitSaveCsvApi(CancellationToken cancellationToken)
    //{
    //    var client = _httpClientFactory.CreateClient();
    //    try
    //    {
    //        var response = await client.GetAsync(_options.Value.AssetURL + "/api/AssetMgmt/Sync/MIDataShare/ExportCSV", cancellationToken);
    //        if (response.IsSuccessStatusCode)
    //        {
    //            Console.WriteLine("CSV file export successfully.");
    //        }
    //        else
    //        {
    //            Console.WriteLine($"Failed to export CSV file: {response.StatusCode}");
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        Console.WriteLine($"Error hitting Save CSV API: {ex.Message}");
    //    }
    //}
    //private async Task HitSaveSMCsvApi(CancellationToken cancellationToken)
    //{
    //    var client = _httpClientFactory.CreateClient();
    //    try
    //    {
    //        var response = await client.GetAsync(_options.Value.AssetURL + "/api/AssetMgmt/SyncSM/MIDataShare/ExportCSV", cancellationToken);
    //        if (response.IsSuccessStatusCode)
    //        {
    //            Console.WriteLine("SM to SM CSV file export successfully.");
    //        }
    //        else
    //        {
    //            Console.WriteLine($"Failed to export SM to SM CSV file: {response.StatusCode}");
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        Console.WriteLine($"Error hitting Save SM to SM CSV API: {ex.Message}");
    //    }
    //}

}

