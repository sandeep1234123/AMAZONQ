using API.CustomeFilter;
using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.SPM.Data;
using BusinessIntelligence.SPM.Data.Request;
using BusinessIntelligence.SPM.Data.Response;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Logging;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Genus.IoT.Integration;
using iText.StyledXmlParser.Jsoup.Parser;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using NLog;
using Org.BouncyCastle.Ocsp;
using Providers;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;
using WS_NotificationService.Interfaces;
using static BusinessIntelligence.MyProvider.Data.Assets.Model.ResourceResponse;

namespace API.Controllers
{
    //[Authorize]
    public class InitialMasterController : BaseAssetMgmtController
    {
        private readonly IInitialMasterService service;
        private readonly ImdmMtrngModeService imdmMtrngModeService;
        private readonly ILogger<InitialMasterController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        private readonly IAuthService authService;
        private readonly IConsumerManagementService consumerManagementService;


        public InitialMasterController(IInitialMasterService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<InitialMasterController> logger, IAuthService authService, ImdmMtrngModeService imdmMtrngModeService, IConsumerManagementService consumerManagementService)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
            this.authService = authService;
            this.imdmMtrngModeService = imdmMtrngModeService;
            this.consumerManagementService = consumerManagementService;
        }

        #region JBVNL292

        [HttpPost("api/jbvvnl/Store/Onboarding")]
        [HttpPost("api/jbvvnl/Store/AttributeChange")]
        [BasicAuth]
        public async Task<IActionResult> CommunicationLogsJBVVNL([FromBody] object payload)
        {
            string requestJson = payload?.ToString() ?? "";
            string transactionId = "";
            string utilityCode = "";
            string changeType = "";
            string ackKey = "";
            try
            {
                using var doc = JsonDocument.Parse(requestJson);

                //Case 1: Onboarding
                if (doc.RootElement.TryGetProperty("TransactionId", out var idElement))
                {
                    transactionId = idElement.GetString() ?? "";

                    if (doc.RootElement.TryGetProperty("OnboardingRequest", out var onboardingReq)
                        && onboardingReq.ValueKind == JsonValueKind.Array
                        && onboardingReq.GetArrayLength() > 0)
                    {
                        var firstReq = onboardingReq[0];
                        if (firstReq.TryGetProperty("UtilityCode", out var utilityElement))
                        {
                            utilityCode = utilityElement.GetString() ?? "";
                        }
                    }

                    changeType = "OnboardingRequest";
                    ackKey = "OnboardingRequestAck";
                }
                //Case 2: AttributeChange (dynamic key like CategoryChange, AddressCorrection, etc.)
                else
                {
                    foreach (var property in doc.RootElement.EnumerateObject())
                    {

                        changeType = "AttributeChange";
                        transactionId = property.Name; // e.g., "CategoryChange", "AddressCorrection"
                        //ackKey = $"{changeType}Ack";
                        ackKey = "CACAck";
                        if (property.Value.ValueKind == JsonValueKind.Array &&
                            property.Value.GetArrayLength() > 0)
                        {
                            var firstReq = property.Value[0];
                            if (firstReq.TryGetProperty("UtilityCode", out var utilityElement))
                            {
                                utilityCode = utilityElement.GetString() ?? "";
                            }

                            //if (firstReq.TryGetProperty("RequestID", out var reqIdElement))
                            //{
                            //    transactionId = reqIdElement.GetString() ?? "";
                            //}
                        }
                        break; // only first property is processed
                    }
                }
            }
            catch (Exception parseEx)
            {
                //Log request & error
                logger.LogError(parseEx, "OnboadingRequest & AttributeChange Failed to parse request payload. TransactionId={TransactionId}, Payload={RequestPayload}", transactionId, requestJson);

            }
            try
            {
                //Success response → dynamic ackKey
                var response = new Dictionary<string, object>
                {
                    [ackKey] = new[]
                    {
                        new
                        {
                            ResultCodeDescription = "Data Received Successfully",
                            UtilityCode = utilityCode
                        }
                    }
                };

                string responseJson = JsonSerializer.Serialize(
                    response,
                    new JsonSerializerOptions { PropertyNamingPolicy = null, DictionaryKeyPolicy = null });

                //Log request + response
                logger.LogInformation("CommunicationLogs Success | TransactionId={TransactionId}, ChangeType={ChangeType}, Request={RequestPayload}, Response={ResponsePayload}",
                    transactionId, changeType, requestJson, responseJson);
                //Save in DB with correct appID + changeType
                await service.ServiceToDbAsync(transactionId, requestJson, responseJson, changeType);

                return new JsonResult(response, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null,
                    DictionaryKeyPolicy = null
                })
                {
                    StatusCode = 200
                };
            }
            catch (Exception ex)
            {
                //Error response → same dynamic ackKey
                var errorResponse = new Dictionary<string, object>
                {
                    [ackKey] = new[]
                    {
                        new
                        {
                            ResultCodeDescription = ex.Message,
                            UtilityCode = utilityCode
                        }
                    }
                };

                string errorJson = JsonSerializer.Serialize(
                    errorResponse,
                    new JsonSerializerOptions { PropertyNamingPolicy = null, DictionaryKeyPolicy = null });

                logger.LogError(ex, "CommunicationLogs Failed | TransactionId={TransactionId}, ChangeType={ChangeType}, Request={RequestPayload}, Response={ResponsePayload}",
                   transactionId, changeType, requestJson, errorJson);

                await service.ServiceToDbAsync(transactionId, requestJson, errorJson, changeType);

                return new JsonResult(errorResponse, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = null,
                    DictionaryKeyPolicy = null
                })
                {
                    StatusCode = 500
                };
            }
        }

        //Unified endpoint → handles Request & Response for a given changeType
        [HttpPost("api/jbvvnl/Process/HandleRequestResponse")]
        public async Task<IActionResult> ProcessAsync()
        {
            var changeTypes = new List<string> { "OnboardingRequest", "AttributeChange" };
            var summary = new List<string>();

            foreach (var changeType in changeTypes)
            {
                // Step 1: Process Stored Requests
                var logs = await service.GetPendingRequestsAsync(changeType, "Stored");

                foreach (var log in logs)
                {
                    string responseJson = string.Empty;
                    string transactionId = string.Empty;

                    try
                    {
                        // LOG REQUEST PAYLOAD
                        logger.LogInformation("Processing {ChangeType} Request - AppId: {AppId}, Payload: {Payload}",
                            changeType, log.AppId, log.RequestPayload);

                        switch (changeType)
                        {
                            case "OnboardingRequest":
                                {
                                    var ackList = new List<BaseAck>();
                                    try
                                    {
                                        using var doc = JsonDocument.Parse(log.RequestPayload);

                                        if (doc.RootElement.TryGetProperty("TransactionId", out var txnId))
                                            transactionId = txnId.GetString() ?? string.Empty;

                                        var requests = doc.RootElement.GetProperty("OnboardingRequest").EnumerateArray();

                                        foreach (var req in requests)
                                        {
                                            var ack = new BaseAck
                                            {
                                                AccountNo = req.TryGetProperty("AccountNo", out var acc)
                                                    ? (acc.ValueKind == JsonValueKind.Number ? acc.GetInt64().ToString() : acc.GetString()) ?? string.Empty
                                                    : string.Empty,
                                                UtilityCode = req.TryGetProperty("UtilityCode", out var uc)
                                                    ? (uc.ValueKind == JsonValueKind.Number ? uc.GetInt64().ToString() : uc.GetString()) ?? string.Empty
                                                    : string.Empty,
                                                ServiceType = req.TryGetProperty("ServiceType", out var st)
                                                    ? (st.ValueKind == JsonValueKind.Number ? st.GetInt64().ToString() : st.GetString())
                                                    : null,
                                                ResultCode = "0",
                                                ResultCodeDescription = "SUCCESS"
                                            };

                                            // Validate RequestID
                                            if (req.TryGetProperty("RequestID", out var rId))
                                            {
                                                if (rId.ValueKind == JsonValueKind.Number)
                                                    ack.RequestID = rId.GetInt64();
                                                else if (rId.ValueKind == JsonValueKind.String && long.TryParse(rId.GetString(), out var parsedId))
                                                    ack.RequestID = parsedId;
                                                else
                                                {
                                                    ack.RequestID = 0;
                                                    ack.ResultCode = "1";
                                                    ack.ResultCodeDescription = "Invalid Request ID; should be a long";//Remove FAIL - 
                                                }
                                            }
                                            else
                                            {
                                                ack.RequestID = 0;
                                                ack.ResultCode = "1";
                                                ack.ResultCodeDescription = "Request ID missing";//Remove FAIL - 
                                            }

                                            // Validate UtilityCode
                                            if (!string.Equals(ack.UtilityCode, "AMISP4", StringComparison.OrdinalIgnoreCase))
                                            {
                                                ack.ResultCode = "1";
                                                ack.ResultCodeDescription = $"Invalid Utility Code '{ack.UtilityCode}'"; //Remove FAIL - 
                                            }

                                            ackList.Add(ack);
                                        }

                                        // Deserialize full payload for service
                                        OnboardingRequestPayload onboardingPayload = null;
                                        try
                                        {
                                            onboardingPayload = JsonSerializer.Deserialize<OnboardingRequestPayload>(log.RequestPayload);
                                        }
                                        catch (JsonException jex)
                                        {
                                            responseJson = JsonSerializer.Serialize(new ConsumerOnboardingResponse
                                            {
                                                TransactionID = transactionId,
                                                OnboardingResponse = ackList.Select(a => new BaseAck
                                                {
                                                    RequestID = a.RequestID,
                                                    AccountNo = a.AccountNo,
                                                    UtilityCode = a.UtilityCode,
                                                    ServiceType = a.ServiceType,
                                                    ResultCode = "1",
                                                    ResultCodeDescription = ($"Invalid JSON format: {jex.Message}")[..Math.Min(199, $"Invalid JSON format: {jex.Message}".Length)]
                                                    //ResultCodeDescription = $"Invalid JSON format: {jex.Message}" //Remove FAIL - 
                                                }).ToList()
                                            });
                                            summary.Add($"OnboardingRequest AppId {log.AppId} failed: Invalid JSON format: {jex.Message}");
                                            break;
                                        }

                                        var firstUtilityCode = onboardingPayload?.OnboardingRequest.FirstOrDefault()?.UtilityCode;
                                        if (!string.Equals(firstUtilityCode, "AMISP4", StringComparison.OrdinalIgnoreCase))
                                        {
                                            responseJson = JsonSerializer.Serialize(new ConsumerOnboardingResponse
                                            {
                                                TransactionID = transactionId,
                                                OnboardingResponse = ackList.Select(a => new BaseAck
                                                {
                                                    RequestID = a.RequestID,
                                                    AccountNo = a.AccountNo,
                                                    UtilityCode = firstUtilityCode ?? string.Empty,
                                                    ServiceType = a.ServiceType,
                                                    ResultCode = "1",
                                                    ResultCodeDescription = ($"Invalid Utility Code '{firstUtilityCode}'")[..Math.Min(199, $"Invalid Utility Code '{firstUtilityCode}'".Length)]
                                                    //ResultCodeDescription = ($"FAIL - Invalid Utility Code '{firstUtilityCode}'")[..Math.Min(199, $"FAIL - Invalid Utility Code '{firstUtilityCode}'".Length)];

                                                }).ToList()
                                            });
                                            summary.Add($"OnboardingRequest AppId {log.AppId} failed: Invalid Utility Code '{firstUtilityCode}'");
                                            break;
                                        }

                                        try
                                        {
                                            await service.ServiceOnboardingData(onboardingPayload, tenantId: 1, userId: 1);
                                            responseJson = JsonSerializer.Serialize(new ConsumerOnboardingResponse
                                            {
                                                TransactionID = transactionId,
                                                OnboardingResponse = ackList
                                            });
                                        }
                                        catch (ArgumentException aex)
                                        {
                                            responseJson = JsonSerializer.Serialize(new ConsumerOnboardingResponse
                                            {
                                                TransactionID = transactionId,
                                                OnboardingResponse = ackList.Select(a => new BaseAck
                                                {
                                                    RequestID = a.RequestID,
                                                    AccountNo = a.AccountNo,
                                                    UtilityCode = a.UtilityCode,
                                                    ServiceType = a.ServiceType,
                                                    ResultCode = "1",
                                                    ResultCodeDescription = aex.Message[..Math.Min(199, aex.Message.Length)]
                                                    //ResultCodeDescription = "FAIL - " + aex.Message
                                                }).ToList()
                                            });
                                            summary.Add($"OnboardingRequest AppId {log.AppId} failed: Service validation error: {aex.Message}");
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        logger.LogError(ex, "Unexpected error in OnboardingRequest for AppId {AppId}", log.AppId);
                                        responseJson = JsonSerializer.Serialize(new ConsumerOnboardingResponse
                                        {
                                            TransactionID = transactionId,
                                            OnboardingResponse = new List<BaseAck>
                                    {
                                        new BaseAck
                                        {
                                            RequestID = 0,
                                            AccountNo = string.Empty,
                                            UtilityCode = string.Empty,
                                            ServiceType = null,
                                            ResultCode = "1",
                                            ResultCodeDescription = ($"Internal Server Error for AppId {log.AppId}")[..Math.Min(199, $"Internal Server Error for AppId {log.AppId}".Length)]
                                            //ResultCodeDescription = $"FAIL - Internal Server Error for AppId {log.AppId}"
                                        }
                                    }
                                        });
                                        summary.Add($"OnboardingRequest AppId {log.AppId} failed: Internal Server Error");
                                    }
                                    break;
                                }

                            case "AttributeChange":
                                {
                                    try
                                    {
                                        Dictionary<string, List<AttributeChangeRequest>> attrPayload = null;
                                        try
                                        {
                                            attrPayload = JsonSerializer.Deserialize<Dictionary<string, List<AttributeChangeRequest>>>(log.RequestPayload);
                                        }
                                        catch (JsonException jex)
                                        {
                                            responseJson = JsonSerializer.Serialize(new AttributeChangeResponse
                                            {
                                                CACResponse = new List<CACAck>
                                        {
                                            new CACAck
                                            {
                                                RequestID = 0,
                                                AccountNo = string.Empty,
                                                UtilityCode = string.Empty,
                                                ResultCode = "1",
                                                ResultCodeDescription = ($"Invalid JSON format: {jex.Message}")[..Math.Min(199, $"Invalid JSON format: {jex.Message}".Length)]
                                                //ResultCodeDescription = $"FAIL -Invalid JSON format: {jex.Message}"
                                            }
                                        }
                                            });
                                            summary.Add($"AttributeChange AppId {log.AppId} failed: Invalid JSON format: {jex.Message}");
                                            break;
                                        }

                                        var attributeChangeRequests = attrPayload?.Values.FirstOrDefault();
                                        if (attributeChangeRequests == null || attributeChangeRequests.Count == 0)
                                        {
                                            responseJson = JsonSerializer.Serialize(new AttributeChangeResponse
                                            {
                                                CACResponse = new List<CACAck>
                                        {
                                            new CACAck
                                            {
                                                RequestID = 0,
                                                AccountNo = string.Empty,
                                                UtilityCode = string.Empty,
                                                ResultCode = "1",
                                                ResultCodeDescription = "AttributeChangeRequest missing or empty"
                                            }
                                        }
                                            });
                                            summary.Add($"AttributeChange AppId {log.AppId} failed: Request missing or empty");
                                            break;
                                        }

                                        var firstUtilityCode = attributeChangeRequests.FirstOrDefault()?.UtilityCode;
                                        if (!string.Equals(firstUtilityCode, "AMISP4", StringComparison.OrdinalIgnoreCase))
                                        {
                                            responseJson = JsonSerializer.Serialize(new AttributeChangeResponse
                                            {
                                                CACResponse = attributeChangeRequests.Select(x => new CACAck
                                                {
                                                    RequestID = x.RequestID,
                                                    AccountNo = x.accountNo,
                                                    UtilityCode = firstUtilityCode ?? string.Empty,
                                                    ResultCode = "1",
                                                    ResultCodeDescription = ($"Invalid Utility Code '{firstUtilityCode}'")[..Math.Min(199, $"Invalid Utility Code '{firstUtilityCode}'".Length)]
                                                    //ResultCodeDescription = $"FAIL -Invalid Utility Code '{firstUtilityCode}'"
                                                }).ToList()
                                            });
                                            summary.Add($"AttributeChange AppId {log.AppId} failed: Invalid Utility Code '{firstUtilityCode}'");
                                            break;
                                        }

                                        try
                                        {
                                            await service.ServiceAttributeData(attributeChangeRequests, tenantId: 1, userId: 1, appid: log.AppId);
                                            responseJson = JsonSerializer.Serialize(new AttributeChangeResponse
                                            {
                                                CACResponse = attributeChangeRequests.Select(x => new CACAck
                                                {
                                                    RequestID = x.RequestID,
                                                    AccountNo = x.accountNo,
                                                    UtilityCode = x.UtilityCode,
                                                    ResultCode = "0",
                                                    ResultCodeDescription = "SUCCESS"
                                                }).ToList()
                                            });
                                        }
                                        catch (ArgumentException aex)
                                        {
                                            responseJson = JsonSerializer.Serialize(new AttributeChangeResponse
                                            {
                                                CACResponse = attributeChangeRequests.Select(x => new CACAck
                                                {
                                                    RequestID = x.RequestID,
                                                    AccountNo = x.accountNo,
                                                    UtilityCode = x.UtilityCode,
                                                    ResultCode = "1",
                                                    ResultCodeDescription = aex.Message[..Math.Min(199, aex.Message.Length)]
                                                    //ResultCodeDescription = "FAIL - " + aex.Message
                                                }).ToList()
                                            });
                                            summary.Add($"AttributeChange AppId {log.AppId} failed: Service validation error: {aex.Message}");
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        logger.LogError(ex, "Unexpected error in AttributeChange for AppId {AppId}", log.AppId);
                                        responseJson = JsonSerializer.Serialize(new AttributeChangeResponse
                                        {
                                            CACResponse = new List<CACAck>
                                            {
                                                new CACAck
                                                {
                                                    RequestID = 0,
                                                    AccountNo = string.Empty,
                                                    UtilityCode = string.Empty,
                                                    ResultCode = "1",
                                                    ResultCodeDescription = ($"Internal Server Error for AppId {log.AppId}")[..Math.Min(199, $"Internal Server Error for AppId {log.AppId}".Length)]
                                                    //ResultCodeDescription = $"FAIL - Internal Server Error for AppId {log.AppId}"
                                                }
                                            }
                                        });
                                        summary.Add($"AttributeChange AppId {log.AppId} failed: Internal Server Error");
                                    }
                                    break;
                                }
                        }

                        // LOG RESPONSE PAYLOAD
                        logger.LogInformation("Generated {ChangeType} Response - AppId: {AppId}, ResponsePayload: {Payload}",
                            changeType, log.AppId, responseJson);

                        await service.UpdateStatusAsync(log.Id, "Response", responseJson);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error processing log with AppId {AppId}", log.AppId);
                        summary.Add($"Processing log AppId {log.AppId} failed: {ex.Message}");
                    }
                }
                // Step 2: Send Response to Utility API
                var responses = await service.GetPendingRequestsAsync(changeType, "Response");
                foreach (var res in responses)
                {
                    try
                    {
                        var tokenData = await authService.GetAccessTokenAsync();
                        using var httpClient = new HttpClient();
                        httpClient.DefaultRequestHeaders.Authorization =
                            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tokenData.AccessToken);

                        string endpoint = res.ChangeType switch
                        {
                            "AttributeChange" => $"{sysConfiguration.RJBaseUrl}/billing/rest/v1/AttributeChangeResponse",
                            "OnboardingRequest" => $"{sysConfiguration.RJBaseUrl}/fgcis-ms-2.0.0/v1/amisp/initialConsumerSyncResponse",
                            _ => throw new InvalidOperationException($"Unknown ChangeType '{res.ChangeType}'")
                        };

                        logger.LogInformation("Sending {ChangeType} Response to {Endpoint} - AppId: {AppId}, Payload: {Payload}",
                            res.ChangeType, endpoint, res.AppId, res.ResponsePayload);

                        var httpContent = new StringContent(res.ResponsePayload, Encoding.UTF8, "application/json");
                        var apiResponse = await httpClient.PostAsync(endpoint, httpContent);
                        string result = await apiResponse.Content.ReadAsStringAsync();

                        logger.LogInformation("Received Utility API Response - AppId: {AppId}, Response: {Response}",
                            res.AppId, result);

                        await service.UpdateStatusAsync(res.Id, "Completed", result, false);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error sending response for AppId {AppId}", res.AppId);
                        summary.Add($"Sending response AppId {res.AppId} failed: {ex.Message}");
                    }
                }
                summary.Add($"Processed {logs.Count} Stored requests and {responses.Count} Response records for {changeType}");
            }

            // Step 3: Process Received Onboarding Requests
            try
            {
                var onboardingReceived = await service.getDataRequestOnBoardingAsync("Recieved");
                foreach (var request in onboardingReceived)
                {
                    try
                    {
                        await service.ProcessOnboardingRequestAsync(request);
                    }
                    catch (Exception ex)
                    {
                        summary.Add($"Processing received OnboardingRequest {request.RequestID} failed: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                summary.Add($"Fetching received OnboardingRequests failed: {ex.Message}");
            }

            // Step 4: Process Update Onboarding Requests
            try
            {

                var onboardingUpdate = await service.getDataRequestOnBoardingAsync("Updated");
                foreach (var request in onboardingUpdate)
                {
                    try
                    {
                        await service.UpdateConsumerOnboadingOperation(request.AccountNo);
                    }
                    catch (Exception ex)
                    {
                        summary.Add($"Updating OnboardingRequest {request.AccountNo} failed: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                summary.Add($"Fetching update OnboardingRequests failed: {ex.Message}");
            }

            return Ok(string.Join(" | ", summary));
        }


        //UpdateKnoToWfm
        [HttpPost]
        [Route("api/jbvvnl/UpdateKnoToWfm")]
        public IActionResult UpdateKnoToWfm([FromBody] List<WfmKnoUpdateRequest> request)
        {
            logger.LogInformation("WFM KNO Update API Started");

            if (request == null || !request.Any())
                return BadRequest("Payload cannot be empty");

            try
            {
                var jsonData = JsonSerializer.Serialize(request);

                var result = service.UpdateKnoToWfm(jsonData, user.UserID);

                if (result.Success)
                {
                    return Ok(new
                    {
                        records = result.Data
                    });
                }

                return StatusCode(result.StatusCode, new
                {
                    status = false,
                    message = result.ErrorMessage
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while updating KNO to WFM");

                return StatusCode(500, new
                {
                    status = false,
                    message = "Something went wrong"
                });
            }
        }

        [HttpPut("api/jbvvnl/ConsumerParameter")]
        public async Task<IActionResult> UpdateConsumer([FromBody] ConsumerParameter Consumer)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await consumerManagementService.UpdateConsumerAsync(Consumer);

            if (result)
                return Ok(new { message = "Consumer updated successfully" });

            return NotFound(new { message = "Consumer not found" });
        }

        #endregion JBVNL292

        #region common
        [HttpGet("api/common/l1-l2-approval-status")]
        public async Task<IActionResult> GetL1L2ApprovalStatus()
        {
            try
            {
                logger.LogInformation("Fetching WFM L1 L2 Approval Status");
                var result = await service.GetL1L2ApprovalStatus();
                return Ok(result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error while fetching WFM data");
                return StatusCode(500, "Error fetching WFM data");
            }
        }
        #endregion

        #region UPPCL
        //Without Async UPPCL Initial Master
        //[HttpPost]
        //[Route("api/AssetMgmt/Sync/InitialMaster/New")]
        //public IActionResult Add([FromBody] InitialMasterSync request)
        //{
        //    logger.LogInformation("Received InitialMasterSync request: {Payload}", JsonSerializer.Serialize(request));
        //    if (request == null)
        //    {
        //        logger.LogWarning("InitialMasterSync request is null.");
        //        return ResourceResponse.CreateResponse("", "", "MDMERR-009", "Request cannot be null.");
        //    }
        //    // PERF: Pass a lightweight RequestContext (if required), keep call synchronous fast
        //    var (requestId, meterNo, responseCode, responseMsg) =
        //        service.AddInitialMaster(new RequestContext(), "AddInitialMaster",
        //            new Dictionary<string, Object> { { "Entity", request } });
        //    logger.LogInformation("InitialMasterSync response: RequestId={RequestId}, MeterNo={MeterNo}, ResponseCode={ResponseCode}, Message={Message}",
        //      requestId, meterNo, responseCode, responseMsg);
        //    return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);

        //}

        //With Async UPPCL Initial Master
        [HttpPost]
        [Route("api/AssetMgmt/Sync/InitialMaster/New")]
        public async Task<IActionResult> AddAsync([FromBody] InitialMasterSync request)
        {
            logger.LogInformation("Received InitialMasterSync request: {Payload}", JsonSerializer.Serialize(request));
            if (request == null)
            {
                logger.LogWarning("InitialMasterSync request is null.");
                return ResourceResponse.CreateResponse("", "", "MDMERR-009", "Request cannot be null.");
            }
            // PERF: Pass a lightweight RequestContext (if required), keep call synchronous fast
            var (requestId, meterNo, responseCode, responseMsg) =
                await service.AddInitialMasterAsync(new RequestContext(), "AddInitialMaster",
                    new Dictionary<string, Object> { { "Entity", request } });
            logger.LogInformation("InitialMasterSync response: RequestId={RequestId}, MeterNo={MeterNo}, ResponseCode={ResponseCode}, Message={Message}",
              requestId, meterNo, responseCode, responseMsg);
            return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);

        }

        [HttpPost]
        [Route("api/AssetMgmt/Sync/InitialMasterSyncSM/New")]
        public IActionResult Add([FromBody] InitialMasterSyncSM request)
        {
            // Log the incoming request
            logger.LogInformation("Received InitialMasterSyncSM request: {Payload}",
                request != null ? JsonSerializer.Serialize(request) : "null");
            if (request == null)
            {
                var errorResponse = ResourceResponse.CreateResponse("", "", "MDMERR-009", "Request cannot be null.");
                logger.LogWarning("InitialMasterSyncSM request is null. Returning error response: {Response}",
                    JsonSerializer.Serialize(errorResponse));
                return errorResponse;
            }

            var (requestId, meterNo, responseCode, responseMsg) =
                service.AddInitialMasterSMToSM(new RequestContext(), "AddInitialMaster",
                    new Dictionary<string, Object> { { "Entity", request } });
            // Log the response
            logger.LogInformation("Response for InitialMasterSyncSM: RequestId={RequestId}, MeterNo={MeterNo}, Code={Code}, Message={Message}",
                requestId, meterNo, responseCode, responseMsg);
            return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);
            //return StatusCode(200);
        }

        //[HttpPost]
        //[Route("api/AssetMgmt/Sync/AttributeChange/New")]
        //public IActionResult AddAttributeChange([FromBody] AttributeChange request)
        //{
        //    logger.LogInformation("Received AttributeChange request: {Payload}",
        //    request != null ? JsonSerializer.Serialize(request) : "null");

        //    if (request == null)
        //    {
        //        var errorResponse = ResourceResponse.CreateResponse("", "", "MDMERR-009", "Request cannot be null.");
        //        logger.LogWarning("AttributeChange request is null. Returning error response: {Response}",
        //            JsonSerializer.Serialize(errorResponse));
        //        return errorResponse;
        //    }

        //    var (requestId, meterNo, responseCode, responseMsg) =
        //        service.AddAttributeMaster(new RequestContext(), "AddAttributeMaster",
        //            new Dictionary<string, Object> { { "Entity", request } });
        //    logger.LogInformation("Response for AttributeChange: RequestId={RequestId}, MeterNo={MeterNo}, Code={Code}, Message={Message}",
        //     requestId, meterNo, responseCode, responseMsg);
        //    return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);

        //}


        [HttpPost]
        [Route("api/AssetMgmt/Sync/AttributeChange/New")]
        public async Task<IActionResult> AddAttributeChange([FromBody] AttributeChange request)
        {
            logger.LogInformation(
                "Received AttributeChange request: {Payload}",
                request != null ? JsonSerializer.Serialize(request) : "null"
            );

            if (request == null)
            {
                var errorResponse = ResourceResponse.CreateResponse(
                    "", "", "MDMERR-009", "Request cannot be null."
                );

                logger.LogWarning(
                    "AttributeChange request is null. Returning error response: {Response}",
                    JsonSerializer.Serialize(errorResponse)
                );

                return errorResponse;
            }

            var (requestId, meterNo, responseCode, responseMsg) =
                await service.AddAttributeMaster(
                    new RequestContext(),
                    "AddAttributeMaster",
                    new Dictionary<string, object>
                    {
                { "Entity", request }
                    });

            logger.LogInformation(
                "Response for AttributeChange: RequestId={RequestId}, MeterNo={MeterNo}, Code={Code}, Message={Message}",
                requestId, meterNo, responseCode, responseMsg
            );

            return ResourceResponse.CreateResponse(
                requestId,
                meterNo,
                responseCode,
                responseMsg
            );
        }

        [HttpPost]
        [Route("api/AssetMgmt/Sync/MultiplyingFactorSync/New")]
        public IActionResult MultiplyingFactorSync([FromBody] MultiplyingFactorSync request)
        {
            logger.LogInformation("Received MultiplyingFactorSync request: {Payload}",
            request != null ? JsonSerializer.Serialize(request) : "null");

            if (request == null)
            {
                var errorResponse = ResourceResponse.CreateResponse("", "", "MDMERR-009", "Request cannot be null.");
                logger.LogWarning("MultiplyingFactorSync request is null. Returning error response: {Response}",
                    JsonSerializer.Serialize(errorResponse));
                return errorResponse;
            }

            var (requestId, meterNo, responseCode, responseMsg) =
                service.MultiplyingFactorSync(new RequestContext(), "MultiplyingFactorSync",
                    new Dictionary<string, Object> { { "Entity", request } });
            logger.LogInformation("Response for MultiplyingFactorSync: RequestId={RequestId}, MeterNo={MeterNo}, Code={Code}, Message={Message}",
             requestId, meterNo, responseCode, responseMsg);
            return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);

        }

        [HttpPost]
        [Route("api/AssetMgmt/Sync/MDMConversionDetails/New")]
        public IActionResult AddMDMConversionDetails([FromBody] OperatingModeConversion operatingModeConversion)
        {
            logger.LogInformation("Received MDMConversionDetails request: {Payload}",
             operatingModeConversion != null ? JsonSerializer.Serialize(operatingModeConversion) : "null");
            if (operatingModeConversion == null || operatingModeConversion.transactions == null)
            {
                var badRequestResponse = new
                {
                    Success = false,
                    StatusCode = 400,
                    ErrorMessage = "Request cannot be null."
                };
                logger.LogWarning("Invalid request: {Response}", JsonSerializer.Serialize(badRequestResponse));
                return BadRequest(badRequestResponse);
            }

            try
            {
                var response = service.MDMCallServices(operatingModeConversion.transactions, operatingModeConversion.clientid);

                // Ensure the response is a valid collection before processing
                if (response is IEnumerable<dynamic> responseList && responseList.Any())
                {
                    var operationResults = responseList.Select(item => new OperationResult
                    {
                        ConsumerNo = item.AccountID?.ToString(),
                        MeterNo = item.MeterNo?.ToString(),
                        RequestId = item.RequestId?.ToString(),
                        Status = item.Status?.ToString() ?? "Failed"
                    }).ToList();

                    var successResponse = new
                    {
                        Success = true,
                        StatusCode = 200,
                        Data = operationResults
                    };

                    logger.LogInformation("Processed MDMConversionDetails successfully: {Response}",
                        JsonSerializer.Serialize(successResponse));

                    return Ok(successResponse);
                }
                else
                {
                    var emptyResponse = new
                    {
                        Success = true,
                        StatusCode = 200,
                        Data = new List<OperationResult>()
                    };

                    logger.LogInformation("MDMConversionDetails response is empty: {Response}",
                        JsonSerializer.Serialize(emptyResponse));

                    return Ok(emptyResponse);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unexpected error while processing MDMConversionDetails request.");

                return StatusCode(500, new
                {
                    Success = false,
                    StatusCode = 500,
                    ErrorMessage = ex.Message,
                    Data = new List<OperationResult>()
                });
            }
        }

        [HttpPost]
        [Route("api/AssetMgmt/Sync/ConversionDetails/New")]
        public IActionResult AddConversionDetails([FromBody] ConversionDetails request)
        {
            if (request == null)
            {
                return ResourceResponse.CreateResponse("", "", "MDMERR-009", "Request cannot be null.");
            }

            var (requestId, meterNo, responseCode, responseMsg) =
                service.AddConversionDetails(new RequestContext(), "AddConversionDetails",
                    new Dictionary<string, Object> { { "Entity", request } });

            return ResourceResponse.CreateResponse(requestId, meterNo, responseCode, responseMsg);

        }

        [HttpPost("api/Integration/Sync/NFMS")]
        public async Task<IActionResult> SyncNFMSData()
        {
            try
            {
                var result = await service.ProcessNFMSDataAsync(); // This internally logs all communication
                logger.LogInformation("NFMS data sync completed at {Time} | TransactionId: {TxnId} | RequestType: {ReqType}", DateTime.UtcNow, result?.TransactionId, result?.RequestType);
                return Ok(new
                {
                    message = "NFMS data processed and logs maintained.",
                    processedTransactionId = result?.TransactionId,
                    requestType = result?.RequestType,
                    status = "completed"
                });
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred during NFMS data sync at {Time}", DateTime.UtcNow);
                // Optional: Log API-level failure in a separate log table or logger
                return StatusCode(500, new
                {
                    message = "Error occurred while syncing NFMS data.",
                    error = ex.Message
                });
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/SPMSync/{accountId}")]
        public IActionResult SPMSync([FromRoute] string accountId)
        {
            if (accountId is null)
            {
                string acc = accountId is null ? "Account Id cannot be null" : "Ok";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {acc}");
            }
            var result = service.SPMSync(accountId);
            if (result.Success)
            {
                return base.PackageAsOkResponse(null, result.Data, OperationStatus.Success);
            }
            else
            {
                string[] messages = new string[] { $"AccountId: {accountId} Not Updated on database", result.ErrorMessage };
                var exception = base.PackageAsBadResponse(null, OperationStatus.Failure, messages, DateTime.Now);
                return StatusCode(result.StatusCode, exception);
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/SPMSyncAttributeChange/{accountId}")]
        public IActionResult SPMSyncAttributeChange([FromRoute] string accountId)
        {
            if (accountId is null)
            {
                string acc = accountId is null ? "Account Id cannot be null" : "Ok";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {acc}");
            }
            var result = service.SPMSyncAC(accountId);
            if (result.Success)
            {
                return base.PackageAsOkResponse(null, result.Data, OperationStatus.Success);
            }
            else
            {
                string[] messages = new string[] { $"AccountId: {accountId} Not Updated on database", result.ErrorMessage };
                var exception = base.PackageAsBadResponse(null, OperationStatus.Failure, messages, DateTime.Now);
                return StatusCode(result.StatusCode, exception);
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/SPMSync/AccountList")]
        public IActionResult GetRequestList([FromQuery] List<string> AccountIDs)
        {
            if (AccountIDs is null)
            {
                string req = AccountIDs is null ? "AccountIDs cannot be null" : "ok";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            var result = service.GetConsumerRegistrations(AccountIDs);

            return base.PackageAsOkResponse(AccountIDs, result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Sync/MIDataShare/ExportCSV")]
        public IActionResult SaveCsv()
        {
            try
            {
                // Create and populate the DownloadView object
                var result = service.SaveDataAsCSV();

                if (!result.isSuccess)
                {
                    return BadRequest("No records found. CSV file not exported.");
                }
                try
                {
                    service.BulkExportInitialMasterStatus(result.fileName,result.meterList);
                }
                catch(Exception ex)
                {
                    return StatusCode(500, new
                    {
                        message = "CSV created but DB update failed",
                        error = ex.Message,
                        fileName = result.fileName
                    });
                }
                return Ok(new
                {
                    message = "CSV file saved successfully.",
                    fileName = result.fileName,
                    totalMeters = result.meterList?.Count ?? 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/SyncSM/MIDataShare/ExportCSV")]
        public IActionResult SMSaveCsv()
        {
            try
            {
                // Create and populate the DownloadView object
                var result = service.SMSaveDataAsCSV();

                if (!result.isSuccess)
                {
                    return BadRequest("No records found. CSV file not exported.");
                }
                try
                {
                    service.BulkExportInitialMasterSMStatus(result.fileName, result.meterList);
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new
                    {
                        message = "CSV created but DB update failed",
                        error = ex.Message,
                        fileName = result.fileName
                    });
                }
                return Ok(new
                {
                    message = "CSV file saved successfully.",
                    fileName = result.fileName,
                    totalMeters = result.meterList?.Count ?? 0
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }


        #endregion UPPCL


        #region UPPCLbillingSummery
        [HttpGet]
        [Route("api/AssetMgmt/UPPCL/BillingSummaryReport")]
        public async Task<IActionResult> billingSummaryReport(DateOnly fromDate, DateOnly toDate)
        {
            try
            {
                // 🔹 Step 1: Get Billing Data (MDM)
                DataTable dt = imdmMtrngModeService.GetMDM_DATA(fromDate, toDate);

                // 🔹 Step 2: Get API + MCO merged data
                var result = await service.GetL1L2ApprovalStatusMonthly(fromDate, toDate);

                string monthKey = fromDate.ToString("MMM-yyyy").ToUpper(); // JAN-2026

                // 🔹 Step 3: Convert Billing Data → Lookup
                var billingLookup = dt.AsEnumerable()
                    .Select(row => new
                    {
                        month = row["Month"]?.ToString(),
                        meterType = row["MeterType"]?.ToString(),
                        phaseType = row["PhaseType"]?.ToString(),
                        billingSent = Convert.ToInt32(row["TotalBillingSent"]),
                        billingReceived = Convert.ToInt32(row["TotalBillingReceived"])
                    })
                    .ToDictionary(
                        x => $"{x.month}_{x.meterType}_{x.phaseType}",
                        x => x,
                        StringComparer.OrdinalIgnoreCase
                    );

                // 🔹 Step 4: Normalize function (VERY IMPORTANT)
                string NormalizePhase(string phase)
                {
                    if (string.IsNullOrEmpty(phase)) return "";

                    if (phase.Contains("1"))
                        return "1 Phase Meter";

                    if (phase.Contains("3"))
                        return "3 Phase Meter";

                    return phase.Trim();
                }

                string NormalizeMeter(string meter)
                {
                    return meter?.Trim();
                }

                // 🔹 Step 5: Merge Billing into API result
                foreach (var item in result.data)
                {
                    string normalizedPhase = NormalizePhase(item.phase_type);
                    string normalizedMeter = NormalizeMeter(item.installation_type);

                    string key = $"{monthKey}_{normalizedMeter}_{normalizedPhase}";

                    if (billingLookup.TryGetValue(key, out var bill))
                    {
                        item.billing_sent = bill.billingSent;
                        item.billing_received = bill.billingReceived;
                    }
                    else
                    {
                        item.billing_sent = 0;
                        item.billing_received = 0;
                    }
                }

                // 🔹 Step 6: Return final merged response
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        #endregion

        #region RJ

        [HttpPost]
        [Route("api/AssetMgmt/RJ/Sync/PushConsumerMasterData/New")]
        public IActionResult AddInitialMasterRJ([FromBody]List<InitialMasterSync_RJUpdate> requests)
        {
            try
            {
                var mappedRequests = requests.Select(MapToOldModel).ToList();
                string dateFormat = DateTime.Parse(mappedRequests[0].INSTALLATION_DATE)
                                    .ToString("dd-MM-yyyy");
                mappedRequests[0].INSTALLATION_DATE = dateFormat;

                string updateFormat = DateTime.Parse(mappedRequests[0].UpdateDate)
                                   .ToString("dd-MM-yyyy");
                mappedRequests[0].UpdateDate = updateFormat;


                //direct insert into initialmastersyncrj_nonsmartoldmeter table if issmartmeter = "no" 
                bool isNonSmartMeter = mappedRequests.Any(c => c.isSmartMeter?.Equals("NO", StringComparison.OrdinalIgnoreCase) == false);
                if (!isNonSmartMeter)
                {
                    foreach (var request in mappedRequests)
                    {
                        var parameters = new Dictionary<string, object> { ["Entity"] = request };
                        var serviceResponse = service.AddInitialMasterSyncRJNonSmartOldMeter(
                                    new RequestContext(),
                                    "AddInitialMasterRJ",
                                    parameters, false);
                        return Ok(serviceResponse);
                    }

                }
                else
                {
                    foreach (var request in mappedRequests)
                    {
                        var parameters = new Dictionary<string, object> { ["Entity"] = request };
                        var serviceResponse = service.AddInitialMasterSyncRJNonSmartOldMeter(
                                    new RequestContext(),
                                    "AddInitialMasterRJ",
                                    parameters, true);
                        continue;
                    }
                }

                // Wrap our output in an array
                var results = new List<AmispResponse>();
                // 1) Log the raw incoming array
                logger.LogInformation("AddInitialMasterRJ called with payload: {@Requests}", mappedRequests);
                if (mappedRequests == null || !mappedRequests.Any())
                {
                    return Ok(new[] {
                          new AmispResponse {
                              Status = "Fail",
                              ErrorMessage = "Request array cannot be null or empty."
                          }
                         });
                }
                foreach (var request in mappedRequests)
                {
                    var response = new AmispResponse();

                    if (request == null)
                    {
                        response.Status = "Fail";
                        response.ErrorMessage = "One of the items in the array is null.";
                        logger.LogWarning("AddInitialMasterRJ item failed: request was null.");
                        results.Add(response);
                        continue;
                    }

                    // 2) Date conversion
                    if (!DateTime.TryParseExact(
                            request.INSTALLATION_DATE,
                            "dd-MM-yyyy",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime installationDate))
                    {
                        response.Status = "Fail";
                        response.ErrorMessage = "Invalid date format for INSTALLATION_DATE.";
                        logger.LogWarning(
                            "AddInitialMasterRJ item failed: invalid INSTALLATION_DATE = {Date}",
                            request.INSTALLATION_DATE);
                        results.Add(response);
                        continue;
                    }
                    //request.INSTALLATION_DATE = installationDate.ToString("yyyy-MM-dd");.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture)

                    try
                    {
                        // 3) Call the service (wrapping each request in its own parameter)
                        var parameters = new Dictionary<string, object> { ["Entity"] = request };
                        var serviceResponse = service.AddInitialMasterRJ(
                            new RequestContext(),
                            "AddInitialMasterRJ",
                            parameters);

                        // 4) Log and collect the result
                        logger.LogInformation(
                            "AddInitialMasterRJ service returned for KNO={Kno}: {@ServiceResponse}",
                            request.KNO,
                            serviceResponse);

                        results.Add(serviceResponse);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(
                            ex,
                            "AddInitialMasterRJ unexpected error for KNO={Kno}: {@Request}",
                            request.KNO,
                            request);

                        results.Add(new AmispResponse
                        {
                            Status = "Fail",
                            ErrorMessage = $"Unexpected error: {ex.Message}"
                        });
                    }
                }
                return Ok(results);
            }
            catch(Exception ex)
            {
                throw (ex);
            }

            // 5) Return the array of responses
           
        }


        [HttpPost]
        [Route("api/AssetMgmt/RJ/Sync/PushConsumerMasterData/New1")]
        public IActionResult AddInitialMasterRJ1([FromBody] List<InitialMasterSync_RJUpdate1> requests)
        {
                return Ok();

        }

        private InitialMasterSync_RJ MapToOldModel(InitialMasterSync_RJUpdate sync_RJUpdate)
        {
            return new InitialMasterSync_RJ
            {
                KNO = sync_RJUpdate.KNO,
                SDOCODE = sync_RJUpdate.SDOCODE,
                Name = sync_RJUpdate.Name,
                ACCNO = sync_RJUpdate.ACCNO,
                Address = sync_RJUpdate.Address,
                EmailID = sync_RJUpdate.EmailID,
                MobileNo = sync_RJUpdate.MobileNo,

                TariffCode = sync_RJUpdate.TariffCode,
                Connection_Category = sync_RJUpdate.Connection_Category,
                ConsumerStatus = sync_RJUpdate.ConsumerStatus,

                CONLOAD = Convert.ToDecimal(sync_RJUpdate.CONLOAD),
                SANLOAD = Convert.ToDecimal(sync_RJUpdate.SANLOAD),

                DTCCODE = sync_RJUpdate.DTCCODE,
                XIKVACODE = ParseLong(sync_RJUpdate.XIKVACODE),
                SUBSTATIONCODE = sync_RJUpdate.SUBSTATIONCODE,

                KWORHP = sync_RJUpdate.KWORHP,
                PHASE = sync_RJUpdate.PHASE,

                METERNO = sync_RJUpdate.METERNO,
                METERMAKE = sync_RJUpdate.METERMAKE,
                MTRSTATUS = sync_RJUpdate.MTRSTATUS,

                INSTALLATION_DATE = sync_RJUpdate.INSTALLATION_DATE,

                METERING_VOLTAGE = Convert.ToDecimal(sync_RJUpdate.METERING_VOLTAGE),
                SUPPLY_VOLTAGE = sync_RJUpdate.SUPPLY_VOLTAGE,

                CONTRACTDEMAND = Convert.ToDecimal(sync_RJUpdate.CONTRACTDEMAND),
                MF = Convert.ToSingle(sync_RJUpdate.MF),

                TransactionID = sync_RJUpdate.TransactionID,
                isSmartMeter = sync_RJUpdate.isSmartMeter,
                UpdateDate = sync_RJUpdate.UpdateDate,
                UpdateBy = sync_RJUpdate.UpdateBy,
                StatusRemarks = sync_RJUpdate.StatusRemarks,
                Sync1Remarks = sync_RJUpdate.Sync1Remarks,
                Sync2Remarks= sync_RJUpdate.Sync2Remarks,
                Sync3Remarks= sync_RJUpdate.Sync3Remarks,

                last12MonthAvgConsumption = Convert.ToDouble(sync_RJUpdate.last12MonthAvgConsumption),
                lastFyAvgConsumption = Convert.ToDouble(sync_RJUpdate.lastFyAvgConsumption),
                lastYrSameMonthConsumption = Convert.ToDouble(sync_RJUpdate.lastYrSameMonthConsumption)
            };
        }


        [HttpGet]
        [Route("api/AssetMgmt/InitialMastetRJList/{inputValue}")]
        public IActionResult InitialMastetRJList([FromRoute] string inputValue)
        {
            var result = service.GetInitialMasterSyncRJList(inputValue);
            return Ok(result);
        }
        [HttpPut]
        [Route("api/AssetMgmt/RJ/Sync/BulkInsert")]
        public IActionResult BulkInsertConsumerDetail([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_FILE",
                    "EXCEL file is required"));
            }
            if (!Path.GetExtension(file.FileName)
                .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_FILE_TYPE",
                    "Only .xlsx files are supported"));
            }
            return Ok(service.BulkInsertConsumerDetails(file));
        }

        [HttpPut]
        [Route("api/AssetMgmt/RJ/Sync/BulkUpdate")]
        public IActionResult BulkUpdateConsumerDetail([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_FILE",
                    "EXCEL file is required"));
            }
            if (!Path.GetExtension(file.FileName)
                .Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_FILE_TYPE",
                    "Only .xlsx files are supported"));
            }
            return Ok(service.BulkUpdateConsumerDetails(file));
        }

        private long ParseLong(string value)
        {
            return long.TryParse(value, out var result) ? result : 0;
        }

        private long? ParseNullableLong(string value)
        {
            return long.TryParse(value, out var result) ? result : (long?)null;
        }

        private decimal ParseDecimal(string value)
        {
            return decimal.TryParse(value, out var result) ? result : 0;
        }

        private float ParseFloat(string value)
        {
            return float.TryParse(value, out var result) ? result : 0;
        }

        private double ParseDouble(string value)
        {
            return double.TryParse(value, out var result) ? result : 0;
        }

        [HttpGet]
        [Route("api/AssetMgmt/RJ/MeterChangeData/Get/{MeterNumber}")]
        public IActionResult RJMeterChangeDataSync([FromRoute] string MeterNumber)
        {
            if (string.IsNullOrEmpty(MeterNumber))
            {
                return Ok(new AmispResponse
                {
                    Status = "Fail",
                    ErrorMessage = "Meter Number cannot be null."
                });
            }

            AmispResponse response = service.RJCallServicesAsync(MeterNumber); // Direct synchronous call

            if (response == null)
            {
                return Ok(new AmispResponse
                {
                    Status = "Fail",
                    ErrorMessage = "Service response was null."
                });
            }

            return Ok(response);
        }

        #endregion RJ


        #region MSEDCL



        [HttpGet("api/AssetMgmt/MSEDCL/NewServiceConnection")]
        public IActionResult GetApplicationDetails(string searchParameter, string searchParameterValue)
        {
            try
            {
                var result = service.GetApplicationDetailsAsync(searchParameter, searchParameterValue);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        [HttpPost]
        [Route("api/AssetMgmt/Sync/MSEDCL/MeterAddReplace/FeederDTDetails/New")]
        public IActionResult AddInitialMaster_MSEDCL([FromBody] InitialMaster_MSEDCL request)
        {
            if (request is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            return base.AddResource_MSEDCL(request);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MSEDCLSync/{requestId}")]
        public IActionResult MSEDCLSync([FromRoute] string requestId)
        {
            if (requestId is null)
            {
                string req = requestId is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            var result = service.MSEDCLSync(requestId);
            if (result.Success)
            {
                return base.PackageAsOkResponse(null, result.Data, OperationStatus.Success);
            }
            else
            {
                string[] messages = new string[] { $"RequestId: {requestId} Not Updated on database", result.ErrorMessage };
                var exception = base.PackageAsBadResponse(null, OperationStatus.Failure, messages, DateTime.Now);
                return StatusCode(result.StatusCode, exception);
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/MSEDCLSync/RequestList")]
        public IActionResult GetRequestList_MSEDCL([FromQuery] List<string> RegisterIDs)
        {
            if (RegisterIDs is null)
            {
                string req = RegisterIDs is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }
            var result = service.GetConsumerRegistrations_MSEDCL(RegisterIDs);

            return base.PackageAsOkResponse(RegisterIDs, result);

        }



        [HttpPost]
        [Route("api/AssetMgmt/MSEDCL/Sync/PushPN33/New")]
        public IActionResult AddPN33ConsumerData([FromBody] List<PN33ConsumerSync> requests)
        {
            logger.LogInformation("AddPN33ConsumerData called with payload: {@Requests}", requests);

            var finalResponse = new PN33BulkResponse();

            // Validate request payload
            if (requests == null || !requests.Any())
            {
                finalResponse.Error = 1;

                finalResponse.ErrorList.Add(new PN33ErrorDetail
                {
                    ConsumerNo = string.Empty,
                    ErrorDesc = "Request array cannot be null or empty."
                });

                return BadRequest(finalResponse);
            }

            foreach (var request in requests)
            {
                try
                {
                    // Null item validation
                    if (request == null)
                    {
                        finalResponse.Error++;

                        finalResponse.ErrorList.Add(new PN33ErrorDetail
                        {
                            ConsumerNo = string.Empty,
                            ErrorDesc = "One of the items in the array is null."
                        });

                        logger.LogWarning("AddPN33ConsumerData item failed: request was null.");

                        continue;
                    }

                    // Date validation
                    if (!string.IsNullOrEmpty(request.SUPPLY_DATE) &&
                        !DateTime.TryParseExact(
                            request.SUPPLY_DATE,
                            "dd-MMM-yy",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out DateTime supplyDate))
                    {
                        finalResponse.Error++;

                        finalResponse.ErrorList.Add(new PN33ErrorDetail
                        {
                            ConsumerNo = request.CONSUMER_NO,
                            ErrorDesc = "Invalid date format for SUPPLY_DATE."
                        });

                        logger.LogWarning(
                            "AddPN33ConsumerData item failed: invalid SUPPLY_DATE = {Date}",
                            request.SUPPLY_DATE);

                        continue;
                    }

                    // Service call
                    var parameters = new Dictionary<string, object>
                    {
                        ["Entity"] = request
                    };

                    var serviceResponse = service.AddInitialMasterMSEDCL(
                        new RequestContext(),
                        "AddPN33Consumer",
                        parameters);

                    logger.LogInformation(
                        "AddPN33Consumer service returned for CONSUMER_NO={ConsumerNo}: {@ServiceResponse}",
                        request.CONSUMER_NO,
                        serviceResponse);

                    // Success/Error handling
                    if (serviceResponse.Status.Equals("Success", StringComparison.OrdinalIgnoreCase))
                    {
                        finalResponse.Success++;
                    }
                    else
                    {
                        finalResponse.Error++;

                        finalResponse.ErrorList.Add(new PN33ErrorDetail
                        {
                            ConsumerNo = request.CONSUMER_NO,
                            ErrorDesc = serviceResponse.ErrorMessage
                        });
                    }
                }
                catch (Exception ex)
                {
                    logger.LogError(
                        ex,
                        "AddPN33ConsumerData unexpected error for CONSUMER_NO={ConsumerNo}: {@Request}",
                        request?.CONSUMER_NO,
                        request);

                    finalResponse.Error++;

                    finalResponse.ErrorList.Add(new PN33ErrorDetail
                    {
                        ConsumerNo = request?.CONSUMER_NO ?? string.Empty,
                        ErrorDesc = ex.Message
                    });
                }
            }

            // HTTP status handling
            if (finalResponse.Error > 0 && finalResponse.Success == 0)
            {
                return BadRequest(finalResponse);
            }

            return Ok(finalResponse);
        }
        #endregion MSEDCL

        #region JVVNL
        [HttpGet("Get_FailedNSC")]
        public IActionResult GetFailedSyncData([FromQuery] string fromDate, [FromQuery] string toDate, [FromQuery] int attemptCount = 5, [FromQuery] int batchSize = 500, [FromQuery] int bufferMins = 30)
        {
            var result = service.GetFailedSyncData(fromDate, toDate, batchSize);

            string jsonString = Newtonsoft.Json.JsonConvert.SerializeObject(result);

            var response = BuildNscDetailView(jsonString);

            return Ok(response);
        }

        [HttpGet]
        [Route("GetFailed_NSCByID/{consumerNo}")]
        public async Task<IActionResult> GetFailedNSCByConsumerNoAsync(string consumerNo)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(consumerNo))
                {
                    return BadRequest(new
                    {
                        Message = "ConsumerNo is required."
                    });
                }

                var data = await service.GetNSCFailedByConsumerNoAsync(consumerNo);

                if (data == null || !data.Any())
                {
                    return NotFound(new
                    {
                        Message = $"No NSC data found for ConsumerNo {consumerNo}."
                    });
                }

                var result = BuildNscDetailViewByID(data); 

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Error = "Failed to fetch NSC details",
                    Exception = ex.Message
                });
            }
        }


        [HttpPost("ProcessMDMtoUBS")]
        public async Task<IActionResult> SendToExternal([FromBody] MeterInstallationModel request)
        {
            if (request == null)
                return BadRequest("Invalid payload");

                 service.SendToExternalApi(request);

            return  Ok("Success");
        }
        protected object BuildNscDetailView(string jsonString)
        {
            if (string.IsNullOrEmpty(jsonString))
                return null;

            List<object> rowData = new List<object>();

            JToken parsed = JToken.Parse(jsonString);

            if (parsed is JArray arr)
            {
                foreach (var item in arr)
                    AddRowData(item, rowData);
            }
            else if (parsed.Type == JTokenType.Object)
            {
                AddRowData(parsed, rowData);
            }
            var headingData = new List<object>
       {
           new { name = "consumerno", visible = true, columnName = "consumerno" },
           new { name = "oldmeternumber", visible = true, columnName = "oldmeternumber" },
           new { name = "replacedate", visible = true, columnName = "replacedate" },
           new { name = "newmtrno", visible = true, columnName = "newmtrno" },
           new { name = "instltype", visible = true, columnName = "instltype" },
           new { name = "extension", visible = true, columnName = "extension" },
           new { name = "phase", visible = true, columnName = "phase" },

       };
            var actions = new List<object>
       {
           new { label = "Update", actionName = "Edit" }
       };
            var finalView = new
            {
                title = "NSC Details",
                lastLoadTime = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                view = new
                {
                    dataGrid = new
                    {
                        headingData = headingData,
                        options = new
                        {
                            isShowSrNo = true,
                            isEnableTranslation = true,
                            showPaginationRow = false,
                            serverPagination = false
                        },
                        rowData = rowData,
                        actions = actions,
                        pagination = new
                        {
                            currentPage = 1,
                            pageSize = rowData.Count,
                            totalRecords = rowData.Count
                        }
                    }
                },
                operation = new
                {
                    status = "Success",
                    date = DateTime.Now
                }
            };
            return finalView;
        }
        private void AddRowData(JToken raw, List<object> rowData)
        {
            var obj = new Dictionary<string, object>();
                
            obj["consumerno"] = raw["consumerno"]?.ToString() ?? "";
            obj["oldmeternumber"] = raw["oldmeternumber"]?.ToString() ?? "";
            obj["replacedate"] = raw["replacedate"]?.ToString() ?? "";
            obj["newmtrno"] = raw["newmtrno"]?.ToString() ?? "";
            obj["instltype"] = raw["instltype"]?.ToString() ?? "";
            obj["extension"] = raw["extension"]?.ToString() ?? "";
            obj["phase"] = raw["phase"]?.ToString() ?? "";
            
            rowData.Add(obj);
        }

        protected object BuildNscDetailViewByID(object input)
        {
            if (input == null)
                return new { status = "Failed", message = "No data" };

            object payload = input;

            if (input is string str &&
                (str.Trim().StartsWith("{") || str.Trim().StartsWith("[")))
            {
                try
                {
                    payload = JsonSerializer.Deserialize<object>(str);
                }
                catch { }
            }

            return new
            {
                title = "NSC Details",
                lastLoadTime = DateTime.Now,
                data = payload,
                operation = new
                {
                    status = "Success",
                    date = DateTime.Now
                }
            };
        }

        #endregion

        #region SmartMeterReplacementAlertSMS

        /// <summary>
        ///cpsdcl meter replacement notification api
        /// </summary>
        [AllowAnonymous]
        [HttpPost("api/AssetMgmt/SmartMeterReplacement/SendAlertSMS")]
        public async Task<IActionResult> SendSmartMeterReplacementAlertSMS([FromBody] SmartMeterReplacementSmsRequest request)
        {
            if (request is null)
            {
                return base.PackageAsBadResponse(null, OperationStatus.ValidationFailure, new string[] { "Request payload is required." });
            }


            if (!TryGetBasicAuthCredentials(out string username, out string password))
            {
                return base.PackageAsBadResponse(null, OperationStatus.ValidationFailure,
                    new string[] { "A valid Basic Authorization header (username and password) is required." });
            }

            var validationErrors = new List<string>();
            if (string.IsNullOrWhiteSpace(request.MobileNumber)) validationErrors.Add("MobileNumber is required.");
            if (string.IsNullOrWhiteSpace(request.ConsumerNumber)) validationErrors.Add("ConsumerNumber is required.");
            if (string.IsNullOrWhiteSpace(request.OldMeterNumber)) validationErrors.Add("OldMeterNumber is required.");
            if (string.IsNullOrWhiteSpace(request.ReplacementDate)) validationErrors.Add("ReplacementDate is required.");
            if (string.IsNullOrWhiteSpace(request.OldMeterReading)) validationErrors.Add("OldMeterReading is required.");
            if (string.IsNullOrWhiteSpace(request.NewMeterNumber)) validationErrors.Add("NewMeterNumber is required.");
            if (string.IsNullOrWhiteSpace(request.NewMeterReading)) validationErrors.Add("NewMeterReading is required.");

            if (validationErrors.Count > 0)
            {
                return base.PackageAsBadResponse(null, OperationStatus.ValidationFailure, validationErrors.ToArray());
            }

            try
            {
                string sender = Configuration["PrakashSmsIntegration:Sender"];
                string templateId = Configuration["PrakashSmsIntegration:TemplateId"];
                string msgTypeId = Configuration["PrakashSmsIntegration:MsgTypeId"];
                string uccGateway = Configuration["PrakashSmsIntegration:UccGateway"];
                string baseUrl = Configuration["PrakashSmsIntegration:SmsApiUrl"];
                string messageTemplate = Configuration["PrakashSmsIntegration:MessageTemplate"];

                if (string.IsNullOrWhiteSpace(sender) ||
                    string.IsNullOrWhiteSpace(templateId) ||
                    string.IsNullOrWhiteSpace(msgTypeId) ||
                    string.IsNullOrWhiteSpace(uccGateway) ||
                    string.IsNullOrWhiteSpace(baseUrl) ||
                    string.IsNullOrWhiteSpace(messageTemplate))
                {
                    return base.PackageAsBadResponse(null, OperationStatus.ValidationFailure,
                        new string[] { "PrakashSmsIntegration settings are not configured in appsettings." });
                }

                string message = messageTemplate
                    .Replace("{ConsumerNumber}", request.ConsumerNumber)
                    .Replace("{OldMeterNumber}", request.OldMeterNumber)
                    .Replace("{ReplacementDate}", request.ReplacementDate)
                    .Replace("{OldMeterReading}", request.OldMeterReading)
                    .Replace("{NewMeterNumber}", request.NewMeterNumber)
                    .Replace("{NewMeterReading}", request.NewMeterReading);

                string smsUrl = $"{baseUrl}?username={Uri.EscapeDataString(username)}" +
                                $"&password={Uri.EscapeDataString(password)}" +
                                $"&to={Uri.EscapeDataString(request.MobileNumber)}" +
                                $"&sender={Uri.EscapeDataString(sender)}" +
                                $"&message={Uri.EscapeDataString(message)}" +
                                $"&template_id={Uri.EscapeDataString(templateId)}" +
                                $"&msgtyp_id={Uri.EscapeDataString(msgTypeId)}" +
                                $"&UCC_GATEWAY={Uri.EscapeDataString(uccGateway)}";

                logger.LogInformation("Sending Smart Meter Replacement Alert SMS to {MobileNumber} via Prakash SMS API.", request.MobileNumber);

                using var httpClient = new HttpClient();
                var apiResponse = await httpClient.GetAsync(smsUrl);
                string gatewayResponse = await apiResponse.Content.ReadAsStringAsync();

                logger.LogInformation("Prakash SMS API response for {MobileNumber} - StatusCode: {StatusCode}, Response: {Response}",
                    request.MobileNumber, (int)apiResponse.StatusCode, gatewayResponse);

                var result = new
                {
                    statusCode = (int)apiResponse.StatusCode,
                    isSuccess = apiResponse.IsSuccessStatusCode,
                    mobileNumber = request.MobileNumber,
                    templateId = templateId,
                    sentMessage = message,
                    gatewayResponse = gatewayResponse
                };

                return base.PackageAsOkResponse(null, result);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Error occurred while sending Smart Meter Replacement Alert SMS: {Message}", exception.Message);
                return PackageAsServerErrorResponse(exception.Message);
            }
        }

        // 
        private bool TryGetBasicAuthCredentials(out string username, out string password)
        {
            username = null;
            password = null;

            string authHeader = Request?.Headers["Authorization"];
            if (string.IsNullOrWhiteSpace(authHeader))
            {
                return false;
            }

            if (!System.Net.Http.Headers.AuthenticationHeaderValue.TryParse(authHeader, out var headerValue) ||
                !"Basic".Equals(headerValue.Scheme, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(headerValue.Parameter))
            {
                return false;
            }

            try
            {
                var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(headerValue.Parameter));
                var parts = decoded.Split(':', 2);
                if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                {
                    return false;
                }

                username = parts[0];
                password = parts[1];
                return true;
            }
            catch
            {
                return false;
            }
        }

        #endregion
    }


    public class SmartMeterReplacementSmsRequest
    {
        public string MobileNumber { get; set; }
        public string ConsumerNumber { get; set; }
        public string OldMeterNumber { get; set; }
        public string ReplacementDate { get; set; }
        public string OldMeterReading { get; set; }
        public string NewMeterNumber { get; set; }
        public string NewMeterReading { get; set; }
    }

}


