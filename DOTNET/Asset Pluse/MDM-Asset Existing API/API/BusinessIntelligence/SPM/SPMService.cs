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
using System.Threading.Tasks;

namespace BusinessIntelligence.SPM
{

    public interface ISPMService
    {
        OperationResults<List<OperationResult>> GetSPMDetail(string data, int userId);
        Task<OperationResults<List<OperationResult>>> GetSPMDetailAsync(string data, int userId);

        OperationResults<List<OperationResult>> GetSPMDetailofAttributeChange(string data, int userId);
    }

    public class SPMService : ISPMService
    {
        private readonly RestClientHelper restClientHelper;
        private readonly SysConfiguration sysConfiguration;
        private readonly IInitialMasterRepository repository;
        string statusCode = "";
        Exception error = null;
        ServiceExecutionStatus serviceExecutionStatus = ServiceExecutionStatus.None;

        public SPMService(IOptions<SysConfiguration> sysConfiguration, RestClientHelper restClientHelper, IInitialMasterRepository repository)
        {
            this.restClientHelper = restClientHelper;
            this.sysConfiguration = sysConfiguration.Value;
            this.repository = repository;
        }
        public OperationResults<List<OperationResult>> GetSPMDetail(string data, int userId)
        {
            var result = new OperationResults<List<OperationResult>>();

            try
            {
                    var consumerRegistration = restClientHelper.SPMPostAsync<List<OperationResult>>(
                    $"{sysConfiguration.SPMBaseUrl}/api/ConsumerRegistration/Consumer_Registration_UPPCL", data).Result;

                    if (consumerRegistration != null && consumerRegistration.Any())
                    {
                        foreach (var registration in consumerRegistration)
                        {
                            // Check if RequestId is not null or empty
                            if (!string.IsNullOrEmpty(registration.RequestId))
                            {
                                string requestIdLower = registration.RequestId.ToLower(); // Normalize for comparison

                                // Call the repository method to update initial master sync status with SPM
                                //repository.UpdateInitialMasterSyncStatusWithOtherSystem(
                                //    registration.ConsumerNo, userId, "SPM", $"SPM Response: {registration.Status}");
                                repository.UpdateInitialMasterSyncStatusWithOtherSystem(
                                    registration.ConsumerNo, userId, "SPM", registration.Status);
                            }
                        }
                        result.Data = consumerRegistration ?? new List<OperationResult>();
                        result.Success = true;
                        result.StatusCode = 200; // OK
                    }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = "; Not Found";
                    result.StatusCode = 404; // Not Found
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

        public async Task<OperationResults<List<OperationResult>>> GetSPMDetailAsync(string data, int userId)
        {
            var result = new OperationResults<List<OperationResult>>();

            try
            {
                var consumerRegistration =  restClientHelper.SPMPostAsync<List<OperationResult>>(
                $"{sysConfiguration.SPMBaseUrl}/api/ConsumerRegistration/Consumer_Registration_UPPCL", data).Result;

                if (consumerRegistration != null && consumerRegistration.Any())
                {
                    foreach (var registration in consumerRegistration)
                    {
                        // Check if RequestId is not null or empty
                        if (!string.IsNullOrEmpty(registration.RequestId))
                        {
                            string requestIdLower = registration.RequestId.ToLower(); // Normalize for comparison

                            // Call the repository method to update initial master sync status with SPM
                            //repository.UpdateInitialMasterSyncStatusWithOtherSystem(
                            //    registration.ConsumerNo, userId, "SPM", $"SPM Response: {registration.Status}");
                            await repository.UpdateInitialMasterSyncStatusWithOtherSystemAsync(
                                registration.ConsumerNo, userId, "SPM", registration.Status);
                        }
                    }
                    result.Data = consumerRegistration ?? new List<OperationResult>();
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
                    result.Success = false;
                    result.ErrorMessage = "; Not Found";
                    result.StatusCode = 404; // Not Found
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

        public OperationResults<List<OperationResult>> GetSPMDetailofAttributeChange(string data, int userId)
        {
            var result = new OperationResults<List<OperationResult>>();

            try
            {
                var consumerRegistration = restClientHelper.SPMPostAsync<List<OperationResult>>($"{sysConfiguration.SPMBaseUrl}/api/AttributeChange/AttributeChange_UPPCL", data).Result;

                if (consumerRegistration != null && consumerRegistration.Any())
                {
                    foreach (var registration in consumerRegistration)
                    {

                        // Check if RequestId is not null or empty
                        if (!string.IsNullOrEmpty(registration.RequestId)) //&& registration.Status.Equals("200")
                        {
                            // Call the repository method to update initial master sync status with SPM
                            repository.UpdateInitialMasterSyncStatusWithOtherSystem(registration.ConsumerNo, userId, "SPM-AC", "SPM Response: " + registration.Status);
                        }
                    }
                    result.Data = consumerRegistration ?? new List<OperationResult>();
                    result.Success = true;
                    result.StatusCode = 200; // OK
                }
                else
                {
                    result.Data = new List<OperationResult>();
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
//public interface ISPMRepository
//{
//    void UpdateInitialMasterSyncStatusWithOtherSystem(string RequestId, int userID);
//    //List<ConnectionDetails> GetMetersDetail(string consumerNumber);
//    //ConnectionDetails GetMeterDetail (string meterNumber);
//}
//public class SPMRepository : BaseApplicationRepository, ISPMRepository
//{
//    protected SPMRepository(DataStoreContext storeContext) : base(storeContext)
//    {
//    }
//    public void UpdateInitialMasterSyncStatusWithOtherSystem(string RequestId, int userID)
//    {
//        try
//        {
//            String sqlQuery = $@"UPDATE initialmastersync SET updatedate = @updatedate, updateby = @createdby, status = 'UPDATED' WHERE requestid = @requestid; ";
//            ParameterCollection parameters = new ParameterCollection();
//            parameters.Add("@requestid", RequestId);
//            parameters.Add<DateTime>("@updatedate", DateTime.Now);
//            parameters.Add("@createdby", userID);
//            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
//            {
//                dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true);
//            }
//            return;
//        }
//        catch (Exception ex)
//        {
//        }
//    }
//}
