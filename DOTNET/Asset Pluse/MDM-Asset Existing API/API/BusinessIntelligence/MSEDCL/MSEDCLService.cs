using BusinessIntelligence.SPM.Data;
using BusinessIntelligence.SPM.Data.Request;
using BusinessIntelligence.SPM.Data.Response;
using BusinessIntelligence.Configuration;
using Genus.IoT.Essentials.Integration;
using Microsoft.Extensions.Options;
using OfficeOpenXml.Drawing.Chart.ChartEx;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Text.Json;
using static Providers.Utility.RestClientHelper;
using System.Linq;
using Genus.IoT.DataPersistence;
using Providers.Repository;
using Providers.Repository.Interfaces;
using Providers.Repository.Data.DTOs.Response;
using BusinessIntelligence.MSEDCL.Data.Response;
using static System.Runtime.InteropServices.JavaScript.JSType;
using System.Threading.Tasks;

namespace BusinessIntelligence.MSEDCL
{
    public interface IMSEDCLService
    {
        OperationResults<List<OperationResult>> GetMSEDCLDetail(string data, int userId);
        //ApplicationDetailsSvcDTO[] getApplicationDetails(string searchParameter, string searchParameterValue);
        ApplicationDetailsSvcDTO[] getApplicationDetails(string searchParameter, string searchParameterValue);
    }
    public class MSEDCLService : IMSEDCLService
    {
        private readonly RestClientHelper restClientHelper;
        private readonly SysConfiguration sysConfiguration;
        private readonly IInitialMasterRepository repository;
        private readonly string _baseUrl = "http://10.10.194.78:8080/axis2/services/NscSmartMeterAssignment?wsdl";
        string statusCode = "";
        Exception error = null;
        ServiceExecutionStatus serviceExecutionStatus = ServiceExecutionStatus.None;
        public MSEDCLService(IOptions<SysConfiguration> sysConfiguration, RestClientHelper restClientHelper, IInitialMasterRepository repository)
        {
            this.restClientHelper = restClientHelper;
            this.sysConfiguration = sysConfiguration.Value;
            this.repository = repository;
        }
        public class MyRequestDto
        {
            public string SearchParameter { get; set; }
            public string SearchParameterValue { get; set; }
            // Add other properties as needed
        }
        public ApplicationDetailsSvcDTO[] getApplicationDetails(string searchParameter, string searchParameterValue)
        {
            ApplicationDetailsSvcDTO[] result = null;
            try
            {
                // Create the request DTO based on the parameters
                var requestDto = new MyRequestDto
                {
                    SearchParameter = searchParameter,
                    SearchParameterValue = searchParameterValue
                };

                // Call the async method and block until it completes
                var response = restClientHelper.GetAsyncWithResponse<MyRequestDto, JsonResponse<List<ApplicationDetailsSvcDTO>>>($"{_baseUrl}", requestDto).GetAwaiter().GetResult();

                if (response != null && response.operation != null && response.operation.Success)
                {
                    result = response.data?.ToArray();
                }
                else
                {
                    Console.WriteLine("Failed to get valid response or operation was not successful.");
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"Error calling web service: {e.Message}");
            }
            return result;
        }
        public OperationResults<List<OperationResult>> GetMSEDCLDetail(string data, int userId)
        {
            var result = new OperationResults<List<OperationResult>>();
            try
            {
                var consumerRegistration = restClientHelper.SPMPostAsync<List<OperationResult>>($"{sysConfiguration.MSEDCLBaseUrl}/MeterAddReplace/FeederDetailsService/saveMeterDetails", data).Result;

                if (consumerRegistration != null && consumerRegistration.Any())
                {
                    foreach (var registration in consumerRegistration)
                    {
                        // Check if RequestId is not null or empty
                        if (!string.IsNullOrEmpty(registration.RequestId))
                        {
                            // Call the repository method to update initial master sync status with SPM
                            repository.UpdateInitialMasterSyncStatusWithMSEDCL(registration.RequestId, userId);
                        }
                    }
                    result.Data = consumerRegistration ?? new List<OperationResult>();
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = consumerRegistration;
                    result.Success = false;
                    result.ErrorMessage = "; Not Found";
                    result.StatusCode = 404; // Internal Server Not Found
                }

            }
            catch (AggregateException ex)
            {
                var errorMessages = ex.InnerExceptions.Select(innerEx => innerEx.Message).ToList();
                Console.WriteLine($"Errors: {string.Join(", ", errorMessages)}");

                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = string.Join("; ", errorMessages);
                result.StatusCode = 500; // Internal Server Error
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");

                result.Data = new List<OperationResult>();
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.StatusCode = 500; // Internal Server Error
            }

            return result;
        }

    }

}
  
