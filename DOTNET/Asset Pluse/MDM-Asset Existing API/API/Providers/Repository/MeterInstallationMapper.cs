using AutoMapper;
using BusinessIntelligence.Mapper;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.DataPersistence;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public class MeterInstallationMapper : BaseApplicationRepository, IMeterInstallationMapper
{
    private readonly IMapper _mapper;
    //private readonly IMeterInstallationRepository _repository;
    private readonly IMeterRepository _meterRepository;
    private readonly NSCConfiguration sysConfiguration;
    private readonly HttpClient _httpClient;
    private readonly ILogger<MeterInstallationMapper> logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private static bool _nscRequestRunning = false;
    private static readonly SemaphoreSlim _nscSemaphore = new(1, 1);

    public MeterInstallationMapper(AssetStoreContext assetStoreContext, IMeterRepository meterRepository, IOptions<NSCConfiguration> sysConfiguration,
   HttpClient httpClient, ILogger<MeterInstallationMapper> _logger, IHttpClientFactory httpClientFactory) : base(assetStoreContext)// Injected HttpClient
    {
        _meterRepository = meterRepository;
        this.sysConfiguration = sysConfiguration.Value;
        _httpClient = httpClient;
        logger = _logger;
        _httpClientFactory = httpClientFactory;
        var config = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<MeterInstallation, MeterInstallationPayload>()
                .ForMember(dest => dest.NscMeteringAndConnectionDetailsTEntity, opt => opt.MapFrom(src => MapMeteringDetails(src, _meterRepository)))
                .ForMember(dest => dest.NscFeasibilityDetailsTEntity, opt => opt.MapFrom(src => MapFeasibilityDetails(src)))
                .ForMember(dest => dest.WfmMeteringAndConnectionRequest, opt => opt.MapFrom(src => MapWfmRequest(src)))
                //.ForMember(dest => dest.MeterReadingMasterEntities, opt => opt.MapFrom(src => MapReadings(src)));
                .AfterMap((src, dest) =>
                {
                    // Use already-mapped MeteringDetails
                    dest.MeterReadingMasterEntities = MapReadings(src, dest.NscMeteringAndConnectionDetailsTEntity);
                });
            // Onboarding ? Consumer
            cfg.CreateMap<OnboardingRequest, Consumer>()
                .ForMember(dest => dest.KNo, opt => opt.MapFrom(src => src.AccountNo))
                .ForMember(dest => dest.ConsumerName, opt => opt.MapFrom(src => src.ConsumerName))
                .ForMember(dest => dest.Mobile, opt => opt.MapFrom(src => src.MobileNumber))
                .ForMember(dest => dest.EmailId, opt => opt.MapFrom(src => src.EmailAddress))
                .ForMember(dest => dest.Address, opt => opt.MapFrom(src => src.PostalAddress));

            // Onboarding ? Meter
            cfg.CreateMap<OnboardingRequest, Meter>()
                .ForMember(dest => dest.MeterNumber, opt => opt.MapFrom(src => src.MeterNumber))
                .ForMember(dest => dest.MultiplicationFactor, opt => opt.MapFrom(src => src.MultiplyingFactor))
                .ForMember(dest => dest.CTWC, opt => opt.MapFrom(src => src.MeterType))
                .ForMember(dest => dest.MeteringMode, opt => opt.MapFrom(src => src.NetMetering))
                .ForMember(dest => dest.PaymentMode, opt => opt.MapFrom(src => src.ConsumerType));


            // Onboarding ? MeterInstallation
            cfg.CreateMap<OnboardingRequest, MeterInstallation>()
                .ForMember(dest => dest.ConsumerNumber, opt => opt.MapFrom(src => src.AccountNo))
                .ForMember(dest => dest.MeterNumber, opt => opt.MapFrom(src => src.MeterNumber))
                .ForMember(dest => dest.MF, opt => opt.MapFrom(src => src.MultiplyingFactor))
                .ForMember(dest => dest.InstallationAddress, opt => opt.MapFrom(src => src.PostalAddress))
                .ForMember(dest => dest.InstallationType, opt => opt.MapFrom(src => src.MeterType))
                .ForMember(dest => dest.MeteringMode, opt => opt.MapFrom(src => src.NetMetering));

        });
        _mapper = config.CreateMapper();
    }


    public bool IsAllowedAMISPCode(string amispCode)
    {
        var allowedCodes = new List<string> { "DV02", "KE01", "PU03" };
        return allowedCodes.Contains(amispCode);
    }
    public MeterInstallationPayload Map(MeterInstallation source)
    {
        return _mapper.Map<MeterInstallationPayload>(source);
    }


    public void SendMeterInstallation(MeterInstallationPayload payload)
    {
        var jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);
        var httpContent = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        var request = new HttpRequestMessage(HttpMethod.Post, sysConfiguration.NSCBaseUrl)
        {
            Content = httpContent
        };
        request.Headers.Add("appServiceKey", sysConfiguration.AppServiceKey);

        logger.LogInformation("NSC Request | AppId: {AppId} | URL: {Url} | Payload: {Payload}",
            payload.NscMeteringAndConnectionDetailsTEntity.AppId,
            sysConfiguration.NSCBaseUrl,
            jsonPayload);

        try
        {
            var response = _httpClient.Send(request); // Synchronous call
            var responseContent = response.Content.ReadAsStringAsync().Result;
            bool isSuccess = response.IsSuccessStatusCode;
            // Insert into communicationlog table
            AddCommunicationLog("NSC", payload.NscMeteringAndConnectionDetailsTEntity.AppId, jsonPayload, responseContent, isSuccess);

            logger.LogInformation("NSC Response | AppId: {AppId} | StatusCode: {StatusCode} | Content: {Content}",
                payload.NscMeteringAndConnectionDetailsTEntity.AppId,
                response.StatusCode,
                responseContent);
        }
        catch (Exception ex)
        {
            // Insert failed attempt in communicationlog
            AddCommunicationLog("NSC", payload.NscMeteringAndConnectionDetailsTEntity.AppId, jsonPayload, ex.Message, false);
            logger.LogError(ex, "NSC Error | AppId: {AppId} | Payload: {Payload}",
                payload.NscMeteringAndConnectionDetailsTEntity.AppId,
                jsonPayload);
        }
    }

    public async Task<string> RetrySendMeterInstallationAsync(MeterInstallationPayload payload)
    {
        try
        {
            await ProcessRequestAsync(payload);
            return "NSC request completed successfully";
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "NSC RetrySend failed");
            return "NSC request failed";
        }
    }

    private async Task ProcessRequestAsync(MeterInstallationPayload payload)
    {
        string jsonPayload = string.Empty;
        string responseContent = string.Empty;

        try
        {
            jsonPayload = System.Text.Json.JsonSerializer.Serialize(payload);
            UpdateCommunicationLog("NSC", payload.NscMeteringAndConnectionDetailsTEntity.AppId, jsonPayload, responseContent, true);
        }
        catch (Exception ex)
        {
            UpdateCommunicationLog(
                "NSC",
                payload.NscMeteringAndConnectionDetailsTEntity.AppId,
                jsonPayload,
                ex.Message,
                false);

            logger.LogError(
                ex,
                "NSC Error | AppId: {AppId}",
                payload.NscMeteringAndConnectionDetailsTEntity.AppId);
            throw;
        }
    }

    public void AddCommunicationLog(string changeType, string appId, string requestPayload, string responsePayload, bool isSuccess)
    {
        string sqlQuery = @"INSERT INTO communicationlog 
                        (changeType, appId, requestPayload, responsePayload, syncRequired, syncAttempts, lastSync_date, status, createdOn)
                        VALUES 
                        (@changeType, @appId, @requestPayload, @responsePayload, @syncRequired, @syncAttempts, @lastSync_date, @status, @createdOn)";
        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@changeType", changeType);
        parameters.Add("@appId", appId);
        parameters.Add("@requestPayload", requestPayload);
        parameters.Add("@responsePayload", responsePayload);
        parameters.Add("@syncRequired", !isSuccess);
        parameters.Add("@syncAttempts", 1);
        parameters.Add("@lastSync_date", DateTime.Now);
        parameters.Add("@status", isSuccess ? "Success" : "Failed");
        parameters.Add("@createdOn", DateTime.Now);
        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        {
            dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
        }
    }
    public void UpdateCommunicationLogforStatus(string changeType, string appId)
    {
        string sqlQuery = @"
                             UPDATE communicationlog
                             SET status=@status                            
                             WHERE 
                                 changeType = @changeType
                                 AND appId = @appId";
        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@changeType", changeType);
        parameters.Add("@appId", appId);
        parameters.Add("@lastSync_date", DateTime.Now);
        parameters.Add("@status", "In progress");
        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        {
            dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
        }
    }
    public void UpdateCommunicationLog(string changeType, string appId, string requestPayload, string responsePayload, bool isSuccess)
    {
        string sqlQuery = @" UPDATE communicationlog
                             SET --responsePayload = @responsePayload,
                                 requestPayload = @requestPayload,
                                 syncRequired = @syncRequired,
                                 syncAttempts = 0,    
                                 lastSync_date = @lastSync_date  ,
                                 status = @status
                             WHERE 
                                 changeType = @changeType
                                 AND appId = @appId";

        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@changeType", changeType);
        parameters.Add("@appId", appId);
        parameters.Add("@requestPayload", requestPayload);
        parameters.Add("@syncRequired", isSuccess);
        parameters.Add("@lastSync_date", DateTime.Now);
        parameters.Add("@status", "In progress");

        using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
        {
            dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
        }
    }

    #region Service

    public void RetryFailedRecords(string changeType, string targetUrl, string authType, // "AppServiceKey", "Basic", "Bearer"
                string authValue, Func<string, HttpRequestMessage> requestBuilder = null, int? syncCount = 5)
    {
        logger.LogInformation("Retry Process Initiated | ChangeType: {ChangeType}", changeType);

        DataTable records = GetPendingRecords(changeType, syncCount);

        logger.LogInformation("{Count} Records Found for Retry | ChangeType: {ChangeType}", records.Rows.Count, changeType);

        foreach (DataRow row in records.Rows)
        {
            int id = Convert.ToInt32(row["id"]);
            try
            {
                string requestPayload = row["requestPayload"]?.ToString();
                string appId = row["appId"]?.ToString();
                string changeTypeValue = row["changeType"]?.ToString();

                var client = _httpClientFactory.CreateClient();
                HttpRequestMessage request;

                if (requestBuilder != null)
                {
                    request = requestBuilder(requestPayload);
                }
                else
                {
                    request = new HttpRequestMessage(HttpMethod.Post, targetUrl)
                    {
                        Content = new StringContent(requestPayload ?? "", Encoding.UTF8, "application/json")
                    };

                    // Flexible Authentication Handling

                    switch (authType?.ToLower())
                    {
                        case "appservicekey":
                            request.Headers.Add("appServiceKey", authValue);
                            break;
                        case "basic":
                            string base64Creds = Convert.ToBase64String(Encoding.UTF8.GetBytes(authValue)); // "username:password"
                            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", base64Creds);
                            break;
                        case "bearer":
                            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authValue);
                            break;
                        default:
                            logger.LogWarning("Unknown authentication type: {AuthType}", authType);
                            break;
                    }
                }

                var response = client.Send(request);
                string responseContent = response.Content.ReadAsStringAsync().Result;
                bool isSuccess = response.IsSuccessStatusCode;

                UpdateRecord(id, responseContent, isSuccess);

                logger.LogInformation("Retry Success | ChangeType: {ChangeType} | AppId: {AppId} | Status: {Status}",
                    changeTypeValue, appId, isSuccess ? "Success" : "Failed");
            }
            catch (Exception ex)
            {
                IncrementAttempts(id, ex?.Message);
                logger.LogError(ex, "Retry Failed | ChangeType: {ChangeType} | Id: {Id}", changeType, id);
            }
        }
    }

    public void RetryFailedRecords(string changeType)
    {
        logger.LogInformation("Retry Process Initiated | ChangeType: {ChangeType}", changeType);

        DataTable records = GetPendingRecords(changeType, null);

        logger.LogInformation("{Count} Records Found for Retry | ChangeType: {ChangeType}", records.Rows.Count, changeType);

        foreach (DataRow row in records.Rows)
        {
            try
            {
                string requestPayload = row["requestPayload"]?.ToString();
                string appId = row["appId"]?.ToString();
                int id = Convert.ToInt32(row["id"]);
                string changeTypeValue = row["changeType"]?.ToString();

                var httpContent = new StringContent(requestPayload ?? "", Encoding.UTF8, "application/json");

                var request = new HttpRequestMessage(HttpMethod.Post, sysConfiguration.NSCBaseUrl)
                {
                    Content = httpContent
                };
                request.Headers.Add("appServiceKey", sysConfiguration.AppServiceKey);

                var response = _httpClient.Send(request);
                var responseContent = response.Content.ReadAsStringAsync().Result;

                bool isSuccess = response.IsSuccessStatusCode;

                UpdateRecord(id, responseContent, isSuccess);

                logger.LogInformation("Retry Success | ChangeType: {ChangeType} | AppId: {AppId} | Status: {Status}",
                    changeTypeValue, appId, isSuccess ? "Success" : "Failed");
            }
            catch (Exception ex)
            {
                int id = Convert.ToInt32(row["id"]);
                IncrementAttempts(id, ex.Message);
                logger.LogError(ex, "Retry Failed | ChangeType: {ChangeType} | Id: {lkId}", changeType, id);
            }
        }
    }

    public DataTable GetPendingRecords(string changeType, int? syncCount = 5)
    {
        string query = @"SELECT id, changeType, appId, requestPayload, responsePayload, 
                                syncRequired, syncAttempts, lastSync_date, status, createdOn 
                           FROM communicationlog 
                          WHERE changeType = @ChangeType  
                            AND syncRequired = TRUE
                            AND ( syncattempts < 1 
                            OR responsepayload ilike '%504 Gateway%'                            
                            OR responsepayload ilike '%502 B%'
                            OR responsePayload ilike '%The request was canceled due to the configured HttpClient.Timeout%')
                            AND syncattempts <= @syncattempts order by id desc";

        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@ChangeType", changeType);
        parameters.Add("@syncattempts", syncCount);

        DataTable dataTable = null;

        using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        {
            dataTable = dataLibrary.SQLGetDataTable(query, parameters);
        }

        logger.LogInformation("Fetched pending retry records for ChangeType: {ChangeType}", changeType);

        return dataTable;
    }
    public void UpdateRecord(int id, string responsePayload, bool isSuccess)
    {
        string sql = @"UPDATE communicationlog
                          SET responsePayload = @ResponsePayload,
                              syncRequired = @SyncRequired,
                              syncAttempts = syncAttempts + 1,
                              lastSync_date = @LastSyncDate,
                              status = @Status
                        WHERE id = @Id";

        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@ResponsePayload", responsePayload);
        parameters.Add("@SyncRequired", !isSuccess);
        parameters.Add("@LastSyncDate", DateTime.UtcNow);
        parameters.Add("@Status", isSuccess ? "Success" : "Failed");
        parameters.Add("@Id", id);

        int identity = -1;
        using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
        {
            identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sql, parameters, true));
        }
        logger.LogInformation("Record Updated | Id: {Id} | Status: {Status}", id, isSuccess ? "Success" : "Failed");
    }

    /// <summary>
    /// Increment Attempts and make syncRequired=false
    /// </summary>
    /// <param name="id"></param>
    public void IncrementAttempts(int id, string msg)
    {
        string sql = @"UPDATE communicationlog
            SET syncRequired = FALSE, 
                syncAttempts = syncAttempts + 1,
                lastSync_date = @LastSyncDate,
                responsePayload = @msg
            WHERE id = @Id";

        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@LastSyncDate", DateTime.UtcNow);
        parameters.Add("@Id", id);

        using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
        {
            dataLibrary.SQLExecuteNonQuery(sql, parameters, true);
        }

        logger.LogWarning("Incremented Sync Attempts for Id: {Id}", id);
    }

    #endregion

    private NscMeteringAndConnectionDetails MapMeteringDetails(MeterInstallation src, IMeterRepository meterRepository)
    {
        var meterDetailsTable = GetMeterDetailsNSC(src.MeterNumber);

        string meterType = null;
        string ratingOfMeter = null;
        string netMeterFlag = null;

        if (meterDetailsTable != null && meterDetailsTable.Rows.Count > 0)
        {
            var row = meterDetailsTable.Rows[0];
            meterType = row["meterType"]?.ToString();
            ratingOfMeter = row["ratingofmeter"]?.ToString();
            netMeterFlag = row["netMeterFlag"]?.ToString();
        }

        return new NscMeteringAndConnectionDetails
        {
            AppId = src.ConsumerNumber,
            MeterSrno = src.MeterNumber,
            MeterMake = "GNS",
            MeterInstalldate = src.InstallationDate?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            MeterManufacturersealNumber = "",//Non Mandatory field
            MeterType = meterType, // Fetched from repository
            RatingOfmeter = ratingOfMeter, // Fetched from repository
            NetMeterFlag = netMeterFlag, // Fetched from repository
            LineCTRatio = AdjustLineCTRatio(src.CTRatio, src.InstallationType),
            LinePTRatio = AdjustLinePTRatio(src.PTRatio, src.InstallationType),
            MeterPTRatio = AdjustMeterPTRatio(src.ExternalPTRatio, src.InstallationType),
            MeterCTRatio = AdjustMeterCTRatio(src.ExternalCTRatio, src.InstallationType)
        };

    }
    string AdjustMeterCTRatio(string? ratio, string meterType)
    {
        if (meterType == "WC Meter")
            return "";

        if (string.IsNullOrEmpty(ratio) || ratio == "0" || ratio == "1")
            return "5/5";

        return ratio;
    }

    string AdjustMeterPTRatio(string? ratio, string meterType)
    {
        if (meterType == "WC Meter")
            return "";

        if (string.IsNullOrEmpty(ratio) || ratio == "0" || ratio == "1")
            return "110/110";

        return ratio;
    }

    string AdjustLineCTRatio(string? ratio, string meterType)
    {
        if (meterType == "WC Meter")
            return "";

        if (string.IsNullOrEmpty(ratio) || ratio == "0" || ratio == "1")
            return "5/5";

        return ratio;
    }

    string AdjustLinePTRatio(string? ratio, string meterType)
    {
        if (meterType == "WC Meter")
            return "";

        if (string.IsNullOrEmpty(ratio) || ratio == "0" || ratio == "1")
            return "110/110";

        return ratio;
    }


    private NscFeasibilityDetails MapFeasibilityDetails(MeterInstallation src)
    {

        string substationCode = string.Empty;
        string feederCode = string.Empty;
        string dtrCode = string.Empty;

        if (!string.IsNullOrWhiteSpace(src.NetworkDeviceCode))
        {
            try
            {
                var parts = src.NetworkDeviceCode.Split('/', StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length >= 2)
                {
                    substationCode = parts[0];
                    feederCode = parts[1];

                    if (parts.Length >= 3)
                    {
                        dtrCode = parts[2];
                    }
                }
            }
            catch
            {
            }
        }

        return new NscFeasibilityDetails
        {
            AmispCode = sysConfiguration.AMISPCode,
            Latitude = src.Latitude != null ? src.Latitude.ToString() : null,
            Longitude = src.Longitude != null ? src.Longitude.ToString() : null,
            DtrCode = dtrCode,
            FeederCode = feederCode,
            SubstaionCode = substationCode
        };
    }

    public WfmMeteringAndConnectionRequest MapWfmRequest(MeterInstallation src)
    {
        var seals = FetchMeterSeals(src.MeterNumber); // fetch from DB

        return new WfmMeteringAndConnectionRequest
        {
            NumberOfBoxSeal = GetSealsByType(seals, "BoxSeal"), //One will be mandatory out of two seal, type P and H
            //NumberOfMeterSeal = GetSealsByType(seals, "MeterSeal"),
            //NumberOfCTPTChamberSeal = GetSealsByType(seals, "CTPTSeal"),
            NumberOfmeterChamberseal = GetSealsByType(seals, "MeterChamberSeal"),//optional type of seals is pp
            NumberOfCTChamberSeal = GetSealsByType(seals, "CTChamberSeal"), //optional type of seals is pp
            NumberOfmeterTPSeal = GetSealsByType(seals, "TPSeal"),//one mandatory type of seals is p
            NumberOfNICSeal = GetSealsByType(seals, "NICSeal"),//one mandatory type of seals is p
            NumberOfmeterBodyseal = GetSealsByType(seals, "BodySeal"),//both are mandatory, type P and P
            NumberOfmeterManufacturerseal = GetSealsByType(seals, "ManufacturerSeal") //optional type of seals is p
        };
    }
    private List<MeterSealDetails> FetchMeterSeals(string meterNumber)
    {
        var sealNames = new Dictionary<string, string>
         {
             { "BodyRHS", "BodySeal" },
             { "BodyLHS", "BodySeal" },
             { "Box1", "BoxSeal" },
             { "Box2", "BoxSeal" },
             { "Terminal1", "TPSeal" },
             { "Nic1", "NICSeal" }

         };

        var seals = new List<MeterSealDetails>();

        foreach (var sealName in sealNames)
        {
            var dt = GetMeterSealsDetailNSC(meterNumber, DateTime.Now, "Installation");

            if (dt?.Rows.Count > 0)
            {
                var matchingRows = dt.Select($"SealName = '{sealName.Key}'");
                foreach (var row in matchingRows)
                {
                    seals.Add(new MeterSealDetails
                    {
                        SealName = row["SealName"].ToString(),
                        SealType = sealName.Value,
                        SealValue = row["SealValue"].ToString()
                    });
                }
            }
        }

        return seals;
    }
    public DataTable GetMeterDetailsNSC(string meterNumber)
    {
        string query = @"
                  WITH meterdetails AS (
                     SELECT 
                         CASE
                             WHEN mi.meteringmode = 'Fwd' AND REPLACE(m.phase, ' ', '') = '1Phase' AND REPLACE(m.ctwc, ' ', '') = 'WC' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN '1PH-STSM'
                             WHEN mi.meteringmode = 'Net' AND REPLACE(m.phase, ' ', '') = '1Phase' AND REPLACE(m.ctwc, ' ', '') = 'WC' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN 'NSM1-PH'
                             WHEN mi.meteringmode = 'Net' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'WC' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN 'NSM3-PH'
                             WHEN mi.meteringmode = 'Fwd' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'WC' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN '3PH-STSM'
                             WHEN mi.meteringmode = 'NetBill' AND REPLACE(m.phase, ' ', '') = '1Phase' AND REPLACE(m.ctwc, ' ', '') = 'WC' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN 'NBSM-1PH'
                             WHEN mi.meteringmode = 'NetBill' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'WC' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN 'NBSM-3PH'
                             WHEN mi.meteringmode = 'Fwd' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'LTCT' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD' THEN '3PLTCTSM'
							 WHEN mi.meteringmode = 'Fwd' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'LTCT' AND mi.extension::jsonb->>'consumerType' = 'TOD' THEN '3LTTOUSM'					  
                             WHEN mi.meteringmode = 'Net' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'LTCT' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN '3PNMLTSM'
                             WHEN mi.meteringmode = 'NetBill' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'HTCT' AND mi.extension::jsonb->>'consumerType' = 'TOD'  THEN 'HTNBTOUS'
                             WHEN mi.meteringmode = 'Fwd' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'HTCT' AND mi.extension::jsonb->>'consumerType' = 'NON-TOD'  THEN 'HTCTPTSM'
					  		WHEN mi.meteringmode = 'Fwd' AND REPLACE(m.phase, ' ', '') = '3Phase' AND REPLACE(m.ctwc, ' ', '') = 'HTCT' AND mi.extension::jsonb->>'consumerType' = 'TOD'  THEN 'HT-TOUSM'
                         END AS newmetertypecode,
	                  	  CASE
                             WHEN mi.meteringmode = 'Fwd' THEN 'N'
                             WHEN mi.meteringmode = 'Net' THEN 'Y'
                             WHEN mi.meteringmode = 'NetBill' THEN 'B'
                         END AS netmetering
                       
                     FROM meter m
                     JOIN meterinstallation mi ON m.mtrno = mi.mtrno
                     WHERE mi.mtrno = @meterNumber
                )
                SELECT 
                    newmetertypecode as meterType,
                    CASE 
                        WHEN newmetertypecode IN ('1PH-STSM', 'NSM1-PH', 'NBSM-1PH') THEN '10-60A'
                        WHEN newmetertypecode IN ('3PH-STSM', 'NSM3-PH', 'NBSM-3PH') THEN '20-100A'
                        WHEN newmetertypecode IN ('3PLTCTSM', '3LTTOUSM', '3PNBLTSM', 'HT-TOUSM', 'HTCTPTSM', 'HTNBTOUS') THEN '05-10A'
                        ELSE ''
                    END AS ratingofmeter,
                	netmetering as netMeterFlag
                FROM meterdetails";


        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@meterNumber", meterNumber);

        using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        {
            return dataLibrary.SQLGetDataTable(query, parameters);
        }
    }

    public DataTable GetMeterSealsDetailNSC(string meterNumber, DateTime eventDate, string eventType)
    {
        string query = @"SELECT SealType, SealName, SealValue 
                         FROM MeterSealDetails 
                         WHERE SealValue IS NOT NULL 
                           AND MtrNo = @meterNumber 
                           AND Event = @event ";

        ParameterCollection parameters = new ParameterCollection();
        parameters.Add("@meterNumber", meterNumber);
        parameters.Add("@event", eventType);
        // parameters.Add<DateTime>("@EventDate", eventDate);

        using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
        {
            return dataLibrary.SQLGetDataTable(query, parameters);
        }
    }

    private List<MeterReadingMasterEntity> MapReadings(MeterInstallation src, NscMeteringAndConnectionDetails meteringDetails)
    {
        // Define the mandatory mapping list
        var mandatoryUnits = new List<(string MeterType, string Unit, string NetMeterFlag, string Phase)>
           {
               ("3PH-STSM", "KVA", "N", "3-PH"),
               ("3PH-STSM", "KVAH", "N", "3-PH"),
               ("3PH-STSM", "KWH", "N", "3-PH"),
               ("3PH-STSM", "KW", "N", "3-PH"),
               ("NBSM-1PH", "KWHX", "B", "1-PH"),
               ("NBSM-1PH", "KW", "B", "1-PH"),
               ("NBSM-1PH", "KWH", "B", "1-PH"),
               ("NBSM-3PH", "KW", "B", "3-PH"),
               ("NBSM-3PH", "KWH", "B", "3-PH"),
               ("NBSM-3PH", "KWHX", "B", "3-PH"),
               ("NBSM-3PH", "KVHX", "B", "3-PH"),
               ("NBSM-3PH", "KVA", "B", "3-PH"),
               ("NBSM-3PH", "KVAH", "B", "3-PH"),
               ("NSM3-PH", "KWHE", "Y", "3-PH"),
               ("NSM3-PH", "KVA", "Y", "3-PH"),
               ("NSM3-PH", "KWH", "Y", "3-PH"),
               ("NSM3-PH", "KVAH", "Y", "3-PH"),
               ("NSM3-PH", "KV-E", "Y", "3-PH"),
               ("NSM3-PH", "KW", "Y", "3-PH"),
               ("NSM1-PH", "KW", "Y", "1-PH"),
               ("NSM1-PH", "KWH", "Y", "1-PH"),
               ("NSM1-PH", "KWHE", "Y", "1-PH"),
               ("1PH-STSM", "KW", "N", "1-PH"),
               ("1PH-STSM", "KWH", "N", "1-PH"),

               ("HTNBTOUS", "KWH", "B", "3-PH"),
               ("HTNBTOUS", "KW", "B", "3-PH"),
               ("HTNBTOUS", "KVAH", "B", "3-PH"),
               ("HTNBTOUS", "KVA", "B", "3-PH"),
               ("HTNBTOUS", "KWHX", "B", "3-PH"),
               ("HTNBTOUS", "KVHX", "B", "3-PH"),

               ("HTNBTOUS", "TOD1_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD2_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD3_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD4_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD5_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD6_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD7_KVAH", "B", "3-PH"),
               ("HTNBTOUS", "TOD8_KVAH", "B", "3-PH"),

               ("HT-TOUSM", "KWH", "N", "3-PH"),
               ("HT-TOUSM", "KW", "N", "3-PH"),
               ("HT-TOUSM", "KVAH", "N", "3-PH"),
               ("HT-TOUSM", "KVA", "N", "3-PH"),

               ("HT-TOUSM", "TOD1_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD2_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD3_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD4_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD5_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD6_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD7_KVAH", "N", "3-PH"),
               ("HT-TOUSM", "TOD8_KVAH", "N", "3-PH"),
           };

        var todTouMap = new Dictionary<string, string>
        {
            { "TOD1_KVAH", "03-05" },
            { "TOD2_KVAH", "05-07" },
            { "TOD3_KVAH", "07-09" },
            { "TOD4_KVAH", "09-11" },
            { "TOD5_KVAH", "11-13" },
            { "TOD6_KVAH", "13-15" },
            { "TOD7_KVAH", "15-17" },
            { "TOD8_KVAH", "17-19" }
        };

        var meterTypeTouMap = new HashSet<string>
        {
            "HTNBTOUS",
            "HT-TOUSM"
        };


        // Get current meter parameters
        string currentType = meteringDetails.MeterType?.Trim().ToUpper();
        string netMeterFlag = meteringDetails.NetMeterFlag?.Trim().ToUpper();
        // string currentPhase = meteringDetails.Phase?.Trim().ToUpper();

        var expectedUnits = mandatoryUnits
            .Where(m => m.MeterType == currentType && m.NetMeterFlag == netMeterFlag)
            .Select(m => m.Unit)
            .Distinct()
            .ToList();

        var actualReadings = src.MeterInitialReadings?
        .Where(r => !string.IsNullOrEmpty(r.ReadingType))
        .Select(r => new
        {
            Unit = r.ReadingType switch
            {
                "readingkVAh" => "KVAH",
                "readingkVA" => "KVA",
                "readingkWh" => "KWH",
                "readingkW" => "KW",
                "readingkWhE" => netMeterFlag == "B" ? "KWHX" : "KWHE",
                "readingkVAhE" => netMeterFlag == "B" ? "KVHX" : "KV-E",

                "TOD1_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD1_KVAH",
                "TOD2_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD2_KVAH",
                "TOD3_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD3_KVAH",
                "TOD4_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD4_KVAH",
                "TOD5_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD5_KVAH",
                "TOD6_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD6_KVAH",
                "TOD7_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD7_KVAH",
                "TOD8_kVAh_Import" when meterTypeTouMap.Contains(currentType) => "TOD8_KVAH",

                _ => null
            },
            Value = r.ReadingValue?.ToString() ?? "0"
        })
        .Where(x => !string.IsNullOrEmpty(x.Unit))
        .GroupBy(x => x.Unit)
        .ToDictionary(g => g.Key, g => g.First().Value);

        //var result = expectedUnits
        //    .Select(unit => new MeterReadingMasterEntity
        //    {
        //        Unit = unit,
        //        Tou = string.Empty,
        //        RegisterReading = actualReadings != null && actualReadings.ContainsKey(unit) ? actualReadings[unit] : "0"
        //    })
        //    .ToList();


        var result = expectedUnits
                     .Select(unit =>
                     {
                         bool isHtTod =
                              meterTypeTouMap.Contains(currentType) &&
                             todTouMap.ContainsKey(unit);

                         return new MeterReadingMasterEntity
                         {
                             Unit = isHtTod ? "KVAH" : unit,
                             Tou = isHtTod ? todTouMap[unit] : string.Empty,
                             RegisterReading = actualReadings != null && actualReadings.ContainsKey(unit)
                                 ? actualReadings[unit]
                                 : "0"
                         };
                     })
                     .ToList();

        return result;
    }

    //Existing code commented
    //private List<MeterReadingMasterEntity> MapReadings(MeterInstallation src)
    //{
    //    return src.MeterInitialReadings?
    //        .Where(r => !string.IsNullOrEmpty(r.ReadingType))
    //        .Select(r =>
    //        {
    //            string unit = r.ReadingType switch
    //            {
    //                "readingkVAh" => "KVAH",
    //                "readingkVA" => "KVA",
    //                "readingkWh" => "KWH",
    //                "readingkW" => "KW",
    //                _ => null
    //            };

    //            if (unit == null)
    //                return null;

    //            return new MeterReadingMasterEntity
    //            {
    //                Unit = unit,
    //                Tou = string.Empty,
    //                RegisterReading = r.ReadingValue?.ToString() ?? "0"
    //            };
    //        })
    //        .Where(e => e != null)
    //        .ToList() ?? new List<MeterReadingMasterEntity>();
    //}

    //private int GetSealCount(List<MeterSealDetails> seals, string sealType)
    //{
    //    return seals.Count(s => s.SealType == sealType);
    //}
    private List<Seal> GetSealsByType(List<MeterSealDetails> seals, string sealType)
    {
        return seals
            .Where(s => s.SealType == sealType)
            .Select(s => new Seal
            {
                TypeOfSeal = "P",//s.SealType,
                SealValue = s.SealValue.Trim().Replace(" ", "")
            })
            .ToList();
    }


    #region JBVNL
    public TDestination Map<TDestination>(OnboardingRequest source)
    {
        return _mapper.Map<TDestination>(source);
    }

    //public Consumer MapToConsumer(OnboardingRequest source)
    //    => Map<Consumer>(source);

    //public Meter MapToMeter(OnboardingRequest source)
    //    => Map<Meter>(source);

    //public MeterInstallation MapToMeterInstallation(OnboardingRequest source)
    //    => Map<MeterInstallation>(source);
    #endregion JBVNL
}

