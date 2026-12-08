using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net.Http;
using System.Threading.Tasks;
using static Providers.Repository.Data.DTOs.Request.WhatsAppIntegration;

namespace BusinessIntelligence.Interface
{
    public interface IMeterInstallationService : IBaseApplicationService
    {
        DataSet GetDetails(string meterNumber);
        DataSet MSEDCL_GetDetails(string meterNumber);
        DataSet GetInstallatedMeterDetails(string meterNumber);
        DataTable Search(RangeRequest request);
        DataTable SelectConsumer(string consumerName);
        DataTable GetInstallatedMetersByConsumerNumber(string consumerNumber);
        DataTable GetInstallatedMeters(List<string> meterNumbers);
        bool MeterSync(Dictionary<string, object> parameters, string operationName = null);
        bool MeterResync(Dictionary<string, object> parameters, string operationName = null);
        void ProcessRetryWithValidation(string changeType, string targetUrl, string authType, string authValue, Func<string, HttpRequestMessage> requestBuilder = null, int? syncCount = 3);
        Task<(bool IsSuccess, string Message, string ErrorDetails)> whatsupService(WhatsAppPayload payload);
        Task<object> UpdateMeterMode(List<UpdateMeterModeData> meters, string clientIp);
        Task<List<CommunicationLog>> GetNSCFailedAsync(string Status, DateTime? fromDate, DateTime? toDate, string appid);
        // Task<CommunicationLog> GetNSCFailedByAppIdAsync(string Status, string AppID);
        Task<List<CommunicationLog>> GetNSCFailedByAppIdAsync(List<string> statuses, string appId);
        Task<List<NscIsEdit>> GetNscEditAsync();
        Task<string> GetMeterNumberByMtrNo(string consumNo);
        Task<MeterInstallationStatusResult> GetInstallationStatusAsync(string lookupKey, string lookupValue);
        Task<List<NSCDashboardResponse>> GetNSCDashboardAsync(string fromdate, string todate, string hierarchy);

        DataTable GetNSCDashboardDetailsAsync(RangeRequest request, string type, string p_offhierarchy, string p_offhierarchy_name);
         DataSet GetNSCDashboardDetailsByConsumerNOAsync( string type,string ConsumerNo);

        Task<ExternalApiResponse> GetNSCDashboardAsyncL1l2(string gaaHierarchyType, string hierarchyCode, string dateFrom, string dateTo, string getData);

        // NSC WORKFLOW

        List<NSCReportResponse> GetNSCDashboardDetailsAsync(
         DateTime fromDate,
         DateTime toDate,
         string zone,
         string circle,
         string division,
         string subdivision,
         int pageStart,
         int pageEnd);

        public Task<List<WFMInstallationReportResponse>> GetWFMInstallationReport(
     string region,
     string zone,
     string circle);
    }

}
