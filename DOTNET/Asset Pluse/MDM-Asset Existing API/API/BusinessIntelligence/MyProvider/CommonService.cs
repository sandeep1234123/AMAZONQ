using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Office2016.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Providers.Common.Data;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;

namespace BusinessIntelligence.MyProvider
{
    public class CommonService : ICommonService
    {
        private readonly ILogger _logger;
        private readonly IConsumerManagementRepository _consumerRepository;
        private readonly IInitialMasterRepository _initialMasterRepository;
        private readonly IMeterRepository _MeterRepository;
        private readonly IInitialMasterService _service;
        private readonly ApplicationUser user;
        private readonly SysConfiguration sysConfiguration;
        private readonly HttpClient _httpClient;
        //rabbitMq
        // QueuePublisher publisher;
        public CommonService(ILogger<CommonService> logger ,IConsumerManagementRepository consumerManagementRepository , IInitialMasterRepository initialMasterRepository,IMeterRepository meterRepository, HttpClient httpClient , InitialMasterService initialMasterService, ApplicationUser user, IOptions<SysConfiguration> sysConfiguration)
        {
            _logger = logger;
            _consumerRepository = consumerManagementRepository;
            _initialMasterRepository = initialMasterRepository;
            _MeterRepository = meterRepository;
            _httpClient = httpClient;
            _service = initialMasterService;
            this.user = user;
            this.sysConfiguration = sysConfiguration.Value;

        }


        #region CommonParameterSyncWithDiffrentSystemService

        public async Task Process(CommonParameterRequest request)
        {
            try
            {
                switch (request.Source)
                {
                    case "Consumer":
                        {
                           
                            bool upsertSuccess = await _consumerRepository.UpsertAsync(new ConsumerknoParameter
                            {
                                Kno = request.kNo,
                                ConsumerNo = request.ConsumerNo,
                                NewMeterNumber = request.MeterNo,
                                ApplicationID = request.ConsumerNo,
                                Source = "Consumer"
                            });

                            if (upsertSuccess)
                            {
                                var consumerRequests = new List<WfmKnoUpdateRequest>
                                                     {
                                                         new WfmKnoUpdateRequest
                                                         {
                                                             consumerNo = request.kNo,
                                                             newMeterNumber = request.MeterNo,
                                                             applicationID = request.ConsumerNo,
                                                             accNo = request.ConsumerNo 
                                                         }
                                                     };

                                var jsonData = System.Text.Json.JsonSerializer.Serialize(consumerRequests);                              
                                var wfmResult =  _service.UpdateKnoToWfm(jsonData, user.UserID);
                            }
                            else
                            {
                                Console.WriteLine("Consumer upsert failed. Skipping WFM update.");
                            }
                            break;
                        }
                    case "ConsumerOnboarded":
                        await _consumerRepository.UpsertAsync(new ConsumerParameter
                        {
                            Kno = request.ConsumerNo,
                            ConsumerName = request.ConsumerName,
                            Email = request.Email,
                            Mobile = request.Mobile,
                            Adds = request.Address,
                            Source = "ConsumerOnboarded"
                        });
                        break;
                    case "Meter":
                        await _MeterRepository.UpsertAsync(new MeterParameter
                        {
                            MeterNo = request.MeterNo,
                            MultiplicationFactor = request.Mf,
                            phasetype = request.phasetype,
                            pymtmode = request.pymtmode,
                            ctwc = request.InstallType,
                            Source = "Meter"
                        });
                        break;
                    case "MeterInstallation":
                        await _initialMasterRepository.UpsertAsync(new MeterinstallationParameter
                        {
                            ConsumerNo = request.ConsumerNo,
                            MeterNo = request.MeterNo,
                            InstallType = request.InstallType,
                            InstallAddress = request.InstallAddress,
                            SanctionedLoad = request.SanctionedLoad,
                            TariffCategory = request.TariffCategory,
                            Latitude = request.Latitude,
                            Longitude = request.Longitude,
                            ConsumerName = request.ConsumerName,
                            ExternalCtRatio = request.ExternalCtRatio,
                            ExternalPtRatio = request.ExternalPtRatio,
                            CtRatio = request.CtRatio,
                            PtRatio = request.PtRatio,
                            LoadUnit = request.LoadUnit,
                            Mf = request.Mf,                         
                            Source = "MeterInstallation"
                        });
                        break;

                    default:
                        throw new ArgumentException($"Invalid source: {request.Source}");
                }
            }
            catch (Exception ex)
            {
                // Consider logging the exception before rethrowing
                throw;
            }
        }
        public async Task<List<CommonParameterRequest>> ProcessGetAllAsync(string status)
        {
            return await _initialMasterRepository.ProcessGetAllAsync(status);
        }

        public async Task<List<IncrementalCommonParameters>> GetData(string AMISPCode)
        {
            return await _initialMasterRepository.GetData(AMISPCode);
        }
        public async Task<List<UPPCLRequestknoUpdateParameters>> GetDataknoUpdate()
        {
            return await _initialMasterRepository.GetDataknoUpdate();
        }

        #region WFM-MDM-Integration
        public async Task WFMProcess(List<IncrementalCommonParameters> requests, string adapterSource)
        {
            try
            {
                var requestList = requests.Select(request => new UPPCLRequestParameters
                {
                    RequestId = request.RequestId,
                    AccountId = request.AccountId,
                    Name = request.ConsumerName,

                    Address1 = request.Address1,
                    Address2 = request.Address2,
                    Address3 = request.Address3,

                    Pincode = request.Pincode,
                    MobileNumber = request.MobileNumber,
                    EmailAddress = request.Email,

                    MeterSerialNumber = request.MeterNumber,
                    MeterMakeName = request.MeterMake,
                    MeterType = request.MeterType,
                    MeterInstallDate = request.MeterInstallDate,

                    DateOfConnection = request.ConnectionDate,

                    SanctionLoad = request.Load,
                    SLUnit = request.LoadUnit,

                    Phase = request.Phase,
                    SupplyVoltage = request.SupplyVoltage,
                    MultiplyingFactor = request.MultiplyingFactor,

                    SubCategoryId = request.Tariff,

                    DivisionCode = request.DivisionCode,
                    SubdivId = request.SubdivisionCode,
                    FeederId = request.FeederCode,
                    DtrId = request.DtrCode,
                    SubstationCode = request.SubstationCode,

                    Latitude = request.Latitude,
                    Longitude = request.Longitude,

                    ConsumerType = request.ConsumerType,
                    ConnectionType = request.ConnectionType,

                    Status = request.Status
                }).ToList();

                // Save all records into integration_synclog
                bool saveSuccess = await _initialMasterRepository
                    .InsertIntegrationSyncLogAsync(requestList);

                if (!saveSuccess)
                {
                    Console.WriteLine("Failed to save records in integration_synclog.");
                    return;
                }

                string jsonData = JsonConvert.SerializeObject(
                    requestList,
                    Formatting.None);

                switch (adapterSource.ToUpper())
                {
                    case "UPPCL":
                        {
                            var result = _service.WFMInternalSync(
                                adapterSource,
                                jsonData,
                                user.UserID);

                            break;
                        }

                    case "CSPDCL":
                        {
                            var result = _service.WFMInternalSync_CSPDCL(
                                adapterSource,
                                jsonData,
                                user.UserID);

                            break;
                        }

                    default:
                        throw new ArgumentException(
                            $"Invalid source: {adapterSource}");
                }

                Console.WriteLine($"Sent {requestList.Count} records to {adapterSource}.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in WFMProcess: {ex.Message}");
                throw;
            }
        }

        //public async Task WFMProcess(List<IncrementalCommonParameters> requests, string adapterSource)
        //{
        //    try
        //    {
        //        switch (adapterSource)
        //        {
        //            case "UPPCL":
        //                {
        //                    List<UPPCLRequestParameters> uppclRequests =
        //                        new List<UPPCLRequestParameters>();

        //                    foreach (var request in requests)
        //                    {
        //                        uppclRequests.Add(new UPPCLRequestParameters
        //                        {
        //                            RequestId = request.RequestId,
        //                            AccountId = request.AccountId,
        //                            Name = request.ConsumerName,

        //                            Address1 = request.Address1,
        //                            Address2 = request.Address2,
        //                            Address3 = request.Address3,

        //                            Pincode = request.Pincode,
        //                            MobileNumber = request.MobileNumber,
        //                            EmailAddress = request.Email,

        //                            MeterSerialNumber = request.MeterNumber,
        //                            MeterMakeName = request.MeterMake,
        //                            MeterType = request.MeterType,
        //                            MeterInstallDate = request.MeterInstallDate,

        //                            DateOfConnection = request.ConnectionDate,

        //                            SanctionLoad = request.Load,
        //                            SLUnit = request.LoadUnit,

        //                            Phase = request.Phase,
        //                            SupplyVoltage = request.SupplyVoltage,
        //                            MultiplyingFactor = request.MultiplyingFactor,

        //                            SubCategoryId = request.Tariff,

        //                            DivisionCode = request.DivisionCode,
        //                            SubdivId = request.SubdivisionCode,
        //                            FeederId = request.FeederCode,
        //                            DtrId = request.DtrCode,
        //                            SubstationCode = request.SubstationCode,

        //                            Latitude = request.Latitude,
        //                            Longitude = request.Longitude,

        //                            ConsumerType = request.ConsumerType,
        //                            ConnectionType = request.ConnectionType,

        //                            Status = request.Status

        //                            //Source = adapterSource
        //                        });
        //                    }

        //                    // Save all records into integration_synclog
        //                    bool saveSuccess =
        //                        await _initialMasterRepository
        //                            .InsertIntegrationSyncLogAsync(uppclRequests);

        //                    if (saveSuccess)
        //                    {
        //                        // Generate JSON exactly as WFM expects
        //                        string jsonData =
        //                            JsonConvert.SerializeObject(
        //                                uppclRequests,
        //                                Formatting.None);

        //                        // Single API call with all records
        //                        var wfmResult =
        //                            _service.WFMInternalSync(adapterSource,
        //                                jsonData,
        //                                user.UserID);

        //                        Console.WriteLine(
        //                            $"Sent {uppclRequests.Count} records to WFM.");
        //                    }
        //                    else
        //                    {
        //                        Console.WriteLine(
        //                            "Failed to save records in integration_synclog.");
        //                    }

        //                    break;
        //                }

        //            case "CSPDCL":
        //                {
        //                    List<UPPCLRequestParameters> uppclRequests =
        //                        new List<UPPCLRequestParameters>();

        //                    foreach (var request in requests)
        //                    {
        //                        uppclRequests.Add(new UPPCLRequestParameters
        //                        {
        //                            RequestId = request.RequestId,
        //                            AccountId = request.AccountId,
        //                            Name = request.ConsumerName,

        //                            Address1 = request.Address1,
        //                            Address2 = request.Address2,
        //                            Address3 = request.Address3,

        //                            Pincode = request.Pincode,
        //                            MobileNumber = request.MobileNumber,
        //                            EmailAddress = request.Email,

        //                            MeterSerialNumber = request.MeterNumber,
        //                            MeterMakeName = request.MeterMake,
        //                            MeterType = request.MeterType,
        //                            MeterInstallDate = request.MeterInstallDate,

        //                            DateOfConnection = request.ConnectionDate,

        //                            SanctionLoad = request.Load,
        //                            SLUnit = request.LoadUnit,

        //                            Phase = request.Phase,
        //                            SupplyVoltage = request.SupplyVoltage,
        //                            MultiplyingFactor = request.MultiplyingFactor,

        //                            SubCategoryId = request.Tariff,

        //                            DivisionCode = request.DivisionCode,
        //                            SubdivId = request.SubdivisionCode,
        //                            FeederId = request.FeederCode,
        //                            DtrId = request.DtrCode,
        //                            SubstationCode = request.SubstationCode,

        //                            Latitude = request.Latitude,
        //                            Longitude = request.Longitude,

        //                            ConsumerType = request.ConsumerType,
        //                            ConnectionType = request.ConnectionType,

        //                            Status = request.Status

        //                            //Source = adapterSource
        //                        });
        //                    }

        //                    // Save all records into integration_synclog
        //                    bool saveSuccess =
        //                        await _initialMasterRepository
        //                            .InsertIntegrationSyncLogAsync(uppclRequests);

        //                    if (saveSuccess)
        //                    {
        //                        // Generate JSON exactly as WFM expects
        //                        string jsonData =
        //                            JsonConvert.SerializeObject(
        //                                uppclRequests,
        //                                Formatting.None);

        //                        // Single API call with all records
        //                        var wfmResult =
        //                            _service.WFMInternalSync(adapterSource,
        //                                jsonData,
        //                                user.UserID);

        //                        Console.WriteLine(
        //                            $"Sent {uppclRequests.Count} records to WFM.");
        //                    }
        //                    else
        //                    {
        //                        Console.WriteLine(
        //                            "Failed to save records in integration_synclog.");
        //                    }

        //                    break;
        //                }

        //            default:
        //                throw new ArgumentException(
        //                    $"Invalid source: {adapterSource}");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        Console.WriteLine(
        //            $"Error in WFMProcess: {ex.Message}");

        //        throw;
        //    }
        //}
        #endregion
        public async Task WFMknoUpdateProcess(List<UPPCLCommonParameterknoUpdate> requests, string adapterSource)
        {
            try
            {
                switch (adapterSource)
                {
                    case "UPPCL":
                        {
                            List<UPPCLRequestknoUpdateParameters> uppclRequests =
                                new List<UPPCLRequestknoUpdateParameters>();

                            foreach (var request in requests)
                            {
                                uppclRequests.Add(new UPPCLRequestknoUpdateParameters
                                {
                                    consumerNo = request.consumerNo,
                                    newMeterNumber = request.newMeterNumber,
                                    applicationID = request.applicationID,
                                    accNo = request.accNo
                                });
                            }

                            // Save all records into integration_synclog
                            bool saveSuccess =
                                await _initialMasterRepository
                                    .InsertknoUpdateLogAsync(uppclRequests);

                            if (saveSuccess)
                            {
                                // Generate JSON exactly as WFM expects
                                string jsonData =
                                    JsonConvert.SerializeObject(
                                        uppclRequests,
                                        Formatting.None);

                                // Single API call with all records
                                var wfmResult =
                                    _service.WFMknoUpdateSync(
                                        jsonData,
                                        user.UserID);

                                Console.WriteLine(
                                    $"Sent {uppclRequests.Count} records to WFM.");
                            }
                            else
                            {
                                Console.WriteLine(
                                    "Failed to save records in integration_synclog.");
                            }

                            break;
                        }

                    default:
                        throw new ArgumentException(
                            $"Invalid source: {adapterSource}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Error in WFMProcess: {ex.Message}");

                throw;
            }
        }

        public async Task<OnboardingTrendResponse> GetOnboardingTrendAsync()
        {
            try
            {
                var url = $"{sysConfiguration.WFMBaseUrl}/mdm/api/meters/onboarding-trend";

                var request = new HttpRequestMessage(HttpMethod.Get, url);

                request.Headers.Authorization =
                    AuthenticationHeaderValue.Parse("Basic SmFpcHVyOkphaXB1ckAzMjE=");

                var response = await _httpClient.SendAsync(request);

                var responseContent = await response.Content.ReadAsStringAsync();


                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(
                        $"API Error. Status Code: {(int)response.StatusCode} - {response.StatusCode}. Response: {responseContent}");
                }

                if (string.IsNullOrWhiteSpace(responseContent))
                {
                    throw new Exception("API returned an empty response.");
                }

                var trimmedResponse = responseContent.TrimStart();

                if (trimmedResponse.StartsWith("<"))
                {
                    throw new Exception(
                        $"API returned HTML instead of JSON. Response: {responseContent}");
                }

                var result = JsonConvert.DeserializeObject<OnboardingTrendResponse>(responseContent);

                if (result == null)
                {
                    throw new Exception("Failed to deserialize API response.");
                }

                return result;
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new Exception($"JSON Parsing Error: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error while calling onboarding trend API: {ex.Message}", ex);
            }
        }

        public async Task<string> GetOnboardingTrendDetailsAsync(string type, bool? ackFailed)
        {
            try
            {
                var url =
                    $"{sysConfiguration.WFMBaseUrl}/api/v1/mdm-onboarding-trend-details?type={type}&ack_failed={ackFailed?.ToString().ToLower()}";

                var request = new HttpRequestMessage(HttpMethod.Get, url);

                request.Headers.Authorization =
                    AuthenticationHeaderValue.Parse("Basic SmFpcHVyOkphaXB1ckAzMjE=");

                var response = await _httpClient.SendAsync(request);

                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(
                        $"API Error. Status Code: {(int)response.StatusCode} - {response.StatusCode}. Response: {responseContent}");
                }

                if (string.IsNullOrWhiteSpace(responseContent))
                {
                    throw new Exception("API returned an empty response.");
                }

                var trimmedResponse = responseContent.TrimStart();

                if (trimmedResponse.StartsWith("<"))
                {
                    throw new Exception(
                        $"API returned HTML instead of JSON. Response: {responseContent}");
                }

                return responseContent;
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Error while calling onboarding trend details API: {ex.Message}", ex);
            }
        }


        public async Task<OnboardingTrendDetailsL1L2Response> GetOnboardingTrendDetailsAsyncl1l2( string type,  string status)
        {
            try
            {
                var url =
                    $"{sysConfiguration.WFMBaseUrl}/api/v1/mdm-onboarding-trend-details?type={type}&status={status}";

                var request = new HttpRequestMessage(HttpMethod.Get, url);

                request.Headers.Authorization =
                    AuthenticationHeaderValue.Parse("Basic SmFpcHVyOkphaXB1ckAzMjE=");

                request.Headers.Accept.Add(
                    new MediaTypeWithQualityHeaderValue("application/json"));

                var response = await _httpClient.SendAsync(request);

                var responseContent = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception(
                        $"API Error. Status Code: {(int)response.StatusCode} - {response.StatusCode}. Response: {responseContent}");
                }

                if (string.IsNullOrWhiteSpace(responseContent))
                {
                    throw new Exception("API returned an empty response.");
                }

                var trimmedResponse = responseContent.TrimStart();

                if (trimmedResponse.StartsWith("<"))
                {
                    throw new Exception(
                        $"API returned HTML instead of JSON. Response: {responseContent}");
                }

                var result =
                    JsonConvert.DeserializeObject<OnboardingTrendDetailsL1L2Response>(
                        responseContent);

                if (result == null)
                {
                    throw new Exception("Failed to deserialize API response.");
                }

                return result;
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new Exception($"JSON Parsing Error: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Error while calling onboarding trend details L1/L2 API: {ex.Message}",
                    ex);
            }
        }

        #endregion

    }
}

