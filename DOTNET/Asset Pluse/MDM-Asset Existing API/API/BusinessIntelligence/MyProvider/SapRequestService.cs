using BusinessIntelligence.Interface;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class SapRequestService : BaseApplicationService, ISapRequestService
    {
        private readonly IMDMSyncServices SyncServices;
        private readonly ISapRequestRepository repository;
        private readonly IFileService fileService;
        private readonly HttpClient httpClient;


        public SapRequestService(ISapRequestRepository sapRequestRepository, HttpClient httpClient, IMDMSyncServices mDMSyncServices, IFileService fileService, ApplicationUser user, IConfiguration configuration,
    IOptions<Dictionary<string, DataPostConfiguration>> postConfig)
            : base(user, configuration)
        {
            this.SyncServices = mDMSyncServices;
            this.repository = sapRequestRepository;
            this.fileService = fileService;
            this.httpClient = httpClient;

        }


        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet Get(string meterNumber)
        {
            return repository.Get(meterNumber, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }
        public DataSet ProcessAppIds(List<string> BPNumber)
        {
            DataSet dataset = new DataSet();
            DataTable dtResult = new DataTable("SapExecutionResult");

            dtResult.Columns.Add("BPNumber");
            dtResult.Columns.Add("MessageId");
            dtResult.Columns.Add("Status");
            dtResult.Columns.Add("HttpStatus");
            dtResult.Columns.Add("Error");

            DataTable dtSapRequest = repository.GetSapRequestsByAppIds(BPNumber);

            if (dtSapRequest == null || dtSapRequest.Rows.Count == 0)
            {
                dataset.Tables.Add(dtResult);
                return dataset;
            }


            Dictionary<string, SapDbConfiguration> configCache =
                new Dictionary<string, SapDbConfiguration>();

            foreach (DataRow row in dtSapRequest.Rows)
            {
                string bpNumber = row["BPNumber"]?.ToString();
                string messageId = row["messageid"]?.ToString();
                string requestPayload = row["requestpayload"]?.ToString();
                string configType = row["requesttype"]?.ToString();

                if (string.IsNullOrWhiteSpace(configType))
                {
                    dtResult.Rows.Add(bpNumber, messageId, "Failed", "", "RequestType is missing.");
                    continue;
                }

                try
                {
                    if (!configCache.ContainsKey(configType))
                    {
                        var dbConfig = repository.GetSapConfiguration(configType);

                        if (dbConfig == null)
                            throw new Exception($"SAP configuration not found for key: {configType}");

                        configCache.Add(configType, dbConfig);
                    }

                    var config = configCache[configType];

                    APIAccessResult result = null;
                    int attempt = 0;
                    bool success = false;

                    // Retry Logic
                    while (attempt <= config.RetryCount && !success)
                    {
                        attempt++;

                        try
                        {

                            var requestMessage = new HttpRequestMessage(HttpMethod.Post, config.Url);
                            requestMessage.Content =
                                new StringContent(requestPayload, Encoding.UTF8, "application/json");

                            result = APIAccessHelper.ExecuteAPI(
                                httpClient,
                                requestMessage,
                                config.TimeOutInSecs);

                            success = result.Status == ServiceExecutionStatus.Success;

                            if (!success && attempt <= config.RetryCount)
                            {
                                Thread.Sleep(config.RetryDelayInSecs * 1000);
                            }
                        }
                        catch (Exception exRetry)
                        {
                            if (attempt > config.RetryCount)
                                throw;

                            Thread.Sleep(config.RetryDelayInSecs * 1000);
                        }
                    }

                    dtResult.Rows.Add(bpNumber, messageId, result?.Status.ToString(), result?.HttpStatus, result?.Error?.Message);

                    repository.UpdateSapRequestStatus(bpNumber, messageId, result?.Status.ToString(), result?.Status == ServiceExecutionStatus.Success, result?.HttpStatus,
                    result?.Error?.Message);
                    bool isSuccess = result?.Status == ServiceExecutionStatus.Success;

                    string remarks = isSuccess
                        ? null
                        : result?.Error?.Message ?? "Unknown error occurred.";

                    string meterNumber = null;

                    if (!string.IsNullOrEmpty(requestPayload))
                    {
                        using (JsonDocument doc = JsonDocument.Parse(requestPayload))
                        {
                            if (doc.RootElement.TryGetProperty("NewMeterNumber", out JsonElement meterElement))
                            {
                                meterNumber = meterElement.GetString();
                            }
                        }
                    }
            //        repository.UpdateMeterInstallationSyncStatus(bpNumber, isSuccess, remarks, meterNumber);
                }
                catch (Exception ex)
                {
                    dtResult.Rows.Add(bpNumber, messageId, "Unhandled",
                        "",
                        ex.Message
                    );
                    repository.UpdateSapRequestStatus(bpNumber, messageId, "Unhandled", false, "",
                        ex.Message
                    );
                }
            }

            dataset.Tables.Add(dtResult);
            return dataset;
        }

        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            SapRequest sapRequestDetails = parameters["Entity"] as SapRequest;

            if (string.IsNullOrWhiteSpace(sapRequestDetails.BPNumber))
            {
                errors.Add("'BPnumber' is required");
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        {

            SapRequest sapRequestDetails = parameters["Entity"] as SapRequest;
            return repository.Update(sapRequestDetails, Context.TenantID, Context.UserID);
        }



    }
}
