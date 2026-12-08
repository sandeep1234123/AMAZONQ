using Dapper;
using Genus.MDM.Message.Broker.Shared.Contracts;
using Genus.MDM.Message.Broker.Shared.Model.Config;
using Genus.Message.Broker.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Npgsql;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Genus.MDM.Message.Broker.Shared.Services
{
    public class MdasBridgeService : IMdasBridgeService
    {
        private readonly MdasBridgeApiConfig _mdasBridgeConfig;
        private readonly ILogger<MdasBridgeService> _logger;
        private readonly DatabaseConfig _dbConfig;
        private const string _meterJobEndpoint = "/adaptors/Integration/meterJob";
        private const string _prepaidParametersJobEndpoint = "/adaptors/Integration/PPEMParameters";
        private const string _touJobEndpoint = "/adaptors/Integration/touJob";
        private const string _checkJobStatusEndpoint = "/adaptors/Integration/check";
        private const string _getCompletedJobCountEndpoint = "/adaptors/Integration/getcompletedjobcount";
        private const string _getRCDCJobStatusEndpoint = "/adaptors/Integration/checkjob";

        public MdasBridgeService(DatabaseConfig dbConfig, MdasBridgeApiConfig mdasBridgeConfig, ILogger<MdasBridgeService> logger)
        {
            _dbConfig = dbConfig;
            _mdasBridgeConfig = mdasBridgeConfig;
            _logger = logger;
        }

        public async Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest)
        {
            MdasBridgeResponse bridgeResponse = new MdasBridgeResponse();
            try
            {
                MeterJobRequest mdasRequest = new MeterJobRequest();
                mdasRequest.meters = new[] { jobRequest.meterid };
                mdasRequest.commandcode = jobRequest.commandcode;
                mdasRequest.payload = jobRequest.payload;
                mdasRequest.clientid = jobRequest.clientid;
                mdasRequest.timeoutdate = jobRequest.timeoutdate;
                mdasRequest.payload = jobRequest.payload.ToString();
                mdasRequest.callbackurl = "NA";
                mdasRequest.jobid = jobRequest.jobid;
                mdasRequest.priority = jobRequest.priority;

                bridgeResponse = await CallMDASBridgeAPI(string.Concat(_mdasBridgeConfig.ServerUrl, _meterJobEndpoint), JsonConvert.SerializeObject(mdasRequest));
                if (bridgeResponse != null && bridgeResponse.StatusCode == 200)
                {
                    var rcdcQuery = @$"
                        UPDATE mdas.meter_rcdc_jobs
                        SET jobstatus = 3, remarks = 'Cancelled By Job: {jobRequest.jobid}'
                        WHERE meterid = @meterid
                          AND jobstatus = 0;
                        INSERT INTO mdas.meter_rcdc_jobs(
	                        meterid, commandcode, payload, jobid, priority, clientid, callbackurl
                        , createddate,  bridgetype, jobstatus, createdby,jobscheduleid)
	                        VALUES (@meterid, @commandcode, @payload, @jobid
                        , @priority, @clientid, @callbackurl
                        , now(), @bridgetype, 0,@createdby,@jobscheduleid);
                        ";
                    using (var connection = new NpgsqlConnection(_dbConfig.MDMConnection))
                    {
                        await connection.OpenAsync();
                        await connection.ExecuteAsync(rcdcQuery, jobRequest, commandTimeout: 200);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogInformation($"AddRCDCJob :: An error occurred > Message: {ex.Message}, InnerExcepton: {ex.InnerException}");
                bridgeResponse.StatusCode = (int)HttpStatusCode.InternalServerError;
                bridgeResponse.Message = ex.Message;
            }
            return bridgeResponse;



        }

        public async Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest, bool isRFMeter = false, string? createdby = null
        , string? clientname = null)
        {
            var fullUrl = isRFMeter ? string.Concat(_mdasBridgeConfig.RFServerUrl, _meterJobEndpoint)
                : string.Concat(_mdasBridgeConfig.ServerUrl, _meterJobEndpoint);
            var payload = System.Text.Json.JsonSerializer.Serialize(jobRequest);
            MdasBridgeResponse response = await CallMDASBridgeAPI(fullUrl, payload);
            return response;
        }


        public async Task<MdasBridgeResponse> AddPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests)
        {
            var fullUrl = string.Concat(_mdasBridgeConfig.ServerUrl, _prepaidParametersJobEndpoint);
            var payload = System.Text.Json.JsonSerializer.Serialize(prepaidParameterRequests);
            MdasBridgeResponse response = await CallMDASBridgeAPI(fullUrl, payload);
            return response;
        }

        public async Task<MdasBridgeResponse> AddTOUJob(TouJobRequest touRequest)
        {
            var fullUrl = string.Concat(_mdasBridgeConfig.ServerUrl, _touJobEndpoint);
            var payload = System.Text.Json.JsonSerializer.Serialize(touRequest);
            MdasBridgeResponse response = await CallMDASBridgeAPI(fullUrl, payload);
            return response;
        }

        public async Task<MdasBridgeResponse> CheckJobRequestStatus(MeterJobStatusRequest meterJobStatusRequest)
        {
            var fullUrl = string.Concat(_mdasBridgeConfig.ServerUrl, _checkJobStatusEndpoint);
            var payload = System.Text.Json.JsonSerializer.Serialize(meterJobStatusRequest);
            MdasBridgeResponse response = await CallMDASBridgeAPI(fullUrl, payload);
            return response;
        }
        public async Task<MdasBridgeResponse> GetCompletedJobCount(MeterJobStatusRequest meterJobStatusRequest)
        {
            var fullUrl = string.Concat(_mdasBridgeConfig.ServerUrl, _getCompletedJobCountEndpoint);
            var payload = System.Text.Json.JsonSerializer.Serialize(meterJobStatusRequest);
            MdasBridgeResponse response = await CallMDASBridgeAPI(fullUrl, payload);
            return response;
        }

        public async Task<MdasBridgeResponse> CallMDASBridgeAPI(string fullUrl, string payload)
        {
            MdasBridgeResponse response = new MdasBridgeResponse();
            try
            {
                using (HttpClient httpClient = new HttpClient())
                {

                    httpClient.Timeout = TimeSpan.FromMinutes(10);

                    if (_mdasBridgeConfig.Authentication.IsRequired)
                    {
                        // Encode credentials in the format "username:password"
                        string credentials = $"{_mdasBridgeConfig.Authentication.UserName}:{_mdasBridgeConfig.Authentication.Password}";
                        string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));

                        // Set the Authorization header with the "Basic" scheme
                        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", encodedCredentials);
                    }

                    HttpContent httpContent = new StringContent(payload, Encoding.UTF8, "application/json");

                    HttpResponseMessage responseMessage = await httpClient.PostAsync(fullUrl, httpContent);

                    if (responseMessage.IsSuccessStatusCode)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                        response.Message = await responseMessage.Content.ReadAsStringAsync();
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.BadRequest;
                        response.Message = await responseMessage.Content.ReadAsStringAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                // Handle any exception that occurred during the request
                _logger.LogInformation($"CallMDASBridgeAPI :: An error occurred > Message: {ex.Message}, InnerExcepton: {ex.InnerException?.Message}");
                response.StatusCode = (int)HttpStatusCode.GatewayTimeout;
                response.Message = ex.Message;
            }
            return response;
        }

        public async Task<MdasBridgeResponse> CallMDASBridgeAPIFileUpload(string fullUrl, IFormFile file)
        {
            var response = new MdasBridgeResponse();

            if (file == null || file.Length == 0)
            {
                response.StatusCode = 500;
                response.Message = "No File Uploaded";
                return response;
            }

            using var content = new MultipartFormDataContent();
            using var fileStream = file.OpenReadStream();
            using var streamContent = new StreamContent(fileStream);

            try
            {
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromMinutes(10);

                    if (_mdasBridgeConfig.Authentication.IsRequired)
                    {
                        // Encode credentials in the format "username:password"
                        string credentials = $"{_mdasBridgeConfig.Authentication.UserName}:{_mdasBridgeConfig.Authentication.Password}";
                        string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));

                        // Set the Authorization header with the "Basic" scheme
                        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", encodedCredentials);
                    }
                    streamContent.Headers.ContentType = new MediaTypeHeaderValue(file.ContentType);
                    content.Add(streamContent, "file", file.FileName);
                    HttpResponseMessage responseMessage = await httpClient.PostAsync(fullUrl, content);

                    if (responseMessage.IsSuccessStatusCode)
                    {
                        response.StatusCode = (int)HttpStatusCode.OK;
                        response.Message = await responseMessage.Content.ReadAsStringAsync();
                    }
                    else
                    {
                        response.StatusCode = (int)HttpStatusCode.BadRequest;
                        response.Message = await responseMessage.Content.ReadAsStringAsync();
                    }

                }
            }
            catch (Exception ex)
            {
                // Handle any exception that occurred during the request
                _logger.LogInformation($"CallMDASBridgeAPIFileUpload :: An error occurred > Message: {ex.Message}, InnerExcepton: {ex.InnerException}");
                response.StatusCode = (int)HttpStatusCode.GatewayTimeout;
                response.Message = ex.Message;
            }

            return response;
        }

        public async Task<MdasBridgeRCDCRefreshResponse> RefreshRCDCJobStatus(MeterJobStatusRequest meterJobStatusRequest)
        {
            var fullUrl = string.Concat(_mdasBridgeConfig.ServerUrl, _getRCDCJobStatusEndpoint);
            var payload = System.Text.Json.JsonSerializer.Serialize(meterJobStatusRequest);
            MdasBridgeRCDCRefreshResponse response = await CallMDASBridgeAPIToRefreshRCDCJobStatus(fullUrl, payload);
            return response;
        }


        public async Task<MdasBridgeRCDCRefreshResponse> CallMDASBridgeAPIToRefreshRCDCJobStatus(string fullUrl,string payload)
        {
            try
            {
                using (HttpClient httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromMinutes(10);

                    if (_mdasBridgeConfig.Authentication.IsRequired)
                    {
                        string credentials =
                            $"{_mdasBridgeConfig.Authentication.UserName}:{_mdasBridgeConfig.Authentication.Password}";

                        string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials));

                        httpClient.DefaultRequestHeaders.Authorization =
                            new AuthenticationHeaderValue("Basic", encodedCredentials);
                    }

                    using HttpContent httpContent =new StringContent(payload, Encoding.UTF8, "application/json");

                    HttpResponseMessage responseMessage =await httpClient.PostAsync(fullUrl, httpContent);

                    string responseContent = await responseMessage.Content.ReadAsStringAsync();
                    _logger.LogInformation($"CallMDASBridgeAPIToRefreshRCDCJobStatus >>>{responseContent}");

                    if (!responseMessage.IsSuccessStatusCode)
                    {
                        _logger.LogError( "CallMDASBridgeAPIToRefreshRCDCJobStatus :: " +
                            "API failed. StatusCode: {StatusCode}, Response: {Response}",
                            responseMessage.StatusCode,
                            responseContent);

                        return new MdasBridgeRCDCRefreshResponse();
                    }

                    MdasBridgeRCDCRefreshResponse? response =
                        System.Text.Json.JsonSerializer.Deserialize<MdasBridgeRCDCRefreshResponse>(
                            responseContent,
                            new JsonSerializerOptions
                            {
                                PropertyNameCaseInsensitive = true
                            });

                    return response ?? new MdasBridgeRCDCRefreshResponse();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("CallMDASBridgeAPIToRefreshRCDCJobStatus >>> {message}",ex.Message);
                return new MdasBridgeRCDCRefreshResponse();
            }
        }
    }
}
