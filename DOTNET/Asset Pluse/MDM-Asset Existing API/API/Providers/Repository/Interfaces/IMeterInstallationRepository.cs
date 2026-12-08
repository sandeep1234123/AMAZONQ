using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;


namespace Providers.Repository.Interfaces
{
    public interface IMeterInstallationRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet MSEDCL_Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet GetInstallatedMeterDetails(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(MeterInstallation installationDetails, string updateStatus, int? OfficeHierarchyId, int? netHierarchyId, int tenantID, int userID);
        string MSEDCL_Add(MeterInstallation_MSEDCL installationDetails, string updateStatus, int? OfficeHierarchyId, int? netHierarchyId, int tenantID, int userID);
        bool Update(MeterInstallation installationDetails, int tenantID, int userID);
        object UpdateObject(MeterInstallation installationDetails, int tenantID, int userID);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SelectConsumer(string consumerNumber);
        DataTable GetInstallatedMetersByConsumerNumber(string consumerNumber);
        DataTable GetInstallatedMeters(List<string> meterNumbers);
        string DTCmaster(DTCmaster_msedcl masterDetails, int tenantID, int userID);
        string Feedermaster(FeederMaster_msedcl masterDetails, int tenantID, int userID);
        string Substationmaster(SubstationMaster_msedcl masterDetails, int tenantID, int userID);
        string MI(MI installationDetails, string updateStatus, int? OfficeHierarchyId, int? netHierarchyId, int tenantID, int userID);
        DataTable GetDTInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetFeederInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetHTCTInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetLTCTInstallatedMeters(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);

        DataTable SearchDTInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SearchFeederInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SearchHTCTInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SearchLTCTInstallated(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false);
        bool MeterSync(string consumerno, string meterno, DateTime SyncDate, string Remarks);
        bool MeterResync(string consumerno, string meterno);
        void RetryFailedRecords(string changeType, string targetUrl, string authType, string authValue, Func<string, HttpRequestMessage> requestBuilder = null, int? syncCount = 5);
        //void AddCommunicationLog(string changeType, string appId, string requestPayload, string responsePayload, bool isSuccess);
        Task WhatSuppRepositoryAsync(string requestPayload, string result);

        Task<List<object>> InsertUpdateMeterMode(List<UpdateMeterModeData> meters, string clientIp);
        Task<List<CommunicationLog>> GetNSCDetailsAsync(string Status, DateTime? fromDate, DateTime? toDate, string appid);
        Task<List<CommunicationLog>> GetNSCFailedByAppIdAsync(List<string> statuses, string appId);

        // Task<CommunicationLog> GetNSCFailedByAppIdAsync(string Status, string AppID);
        Task<List<NscIsEdit>> GetNSCIsEditAsync();

        Task<string> GetMeterNumberByMtrNo(string consumNo);
        void UpdateDTMaster(MeterInstallation installationDetails, int? officeHierarchyId);
        Task<MeterInstallationStatusResult> GetInstallationStatusAsync(string lookupKey, string lookupValue);

        Task<List<NSCDashboardResponse>> GetNSCDashboardAsync(string fromdate, string todate, string hierarchy);
        DataTable GetNSCDashboardDetailsAsync(RangeRequest request, string type, string p_offhierarchy, string p_offhierarchy_name);
        DataSet GetNSCDashboardDetailsByConsumerNOAsync( string type, string ConsumerNO);

        public List<NSCReportResponse> GetNSCDashboardDetailsAsyncUp(DateTime fromDate,DateTime toDate,string zone,string circle,string division,string subdivision,int pageStart,int pageEnd);



        object DeleteMeterInstallationAsync(MeterInstallation meterDetails, string operationName);

        DataTable GetNSCFailedMeters();
        void UpdateNSCFailedLogByMeter(string meterNumber, string status, string message);
        void UpdateNSCFailedLog(string appId, string status, string message);
        NSCCommunicationResponse GenerateNSCCommunicationLog(string meterNumber);
        public Task<WfmApiSchedulerConfig> GetMdmConfigAsync();
        public Task UpsertMdmRecord(WfmMdmRecord r);
        public Task<List<WFMInstallationReportResponse>> GetWFMInstallationReport(string region = null,string zone = null,string circle = null);
    }
}
