using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.SPM;
using BusinessIntelligence.SPM.Data.Request;
using BusinessIntelligence.SPM.Data.Response;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;


namespace BusinessIntelligence.Interface
{
    public interface IInitialMasterService : IBaseApplicationService
    {
        Task<object> ProcessInitialConsumerSyncResponseAsync(string accessToken);
        object MDMCallServices(string[] transactions, string clientId = null);
        OperationResults<List<OperationResult>> SPMSync(string accountid);
        OperationResults<List<OperationResult>> SPMSyncAC(string accountid);
        OperationResults<List<OperationResult>> MSEDCLSync(string requestId);
        DataTable GetConsumerRegistrations(List<string> AccountIDs);
        DataTable GetConsumerRegistrations_MSEDCL(List<string> RegisterIDs);
        DataTable GetApplicationDetailsAsync(string searchParameter, string searchParameterValue);
        void BulkExportInitialMasterStatus(string fileName, List<string> meterList);
        void BulkExportInitialMasterSMStatus(string fileName, List<string> meterList);
        (bool isSuccess, string fileName, List<string> meterList) SaveDataAsCSV();
        (bool isSuccess, string fileName, List<string> meterList) SMSaveDataAsCSV();
        public (string requestId, string meterNo, string responseCode, string responseMsg) AddInitialMaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        public Task<(string requestId, string meterNo, string responseCode, string responseMsg)> AddInitialMasterAsync(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        public (string requestId, string meterNo, string responseCode, string responseMsg) AddConversionDetails(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        public Task<(string requestId, string meterNo, string responseCode, string responseMsg)> AddAttributeMaster(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        public (string requestId, string meterNo, string responseCode, string responseMsg) MultiplyingFactorSync(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        public (string requestId, string meterNo, string responseCode, string responseMsg) AddInitialMasterSMToSM(RequestContext requestContext, string operationName, Dictionary<string, Object> parameters);
        public AmispResponse AddInitialMasterRJ(RequestContext requestContext, string operationName, Dictionary<string, object> parameters);
        public AmispResponse AddInitialMasterSyncRJNonSmartOldMeter(RequestContext requestContext, string operationName, Dictionary<string, object> parameters, bool isSmartMeter);
        AmispResponse RJCallServicesAsync(string mtrno);
        AmispResponse GetRJDetailAsync(string data, int userId);

        #region Async Methods
        Task<NFMSRecord> ProcessNFMSDataAsync();
        Task<string> SendInitialConsumerSyncResponseAsync(string accessToken);
        Task ServiceToDbAsync(string transactionId, string requestPayload, string responsePayload, string ChangeType);
        Task<List<CommunicationLog>> GetPendingRequestsAsync(string changeType, string status);
        Task UpdateStatusAsync(int id, string status, string responsePayload, bool isRequired = true);
        Task ServiceAttributeData(List<AttributeChangeRequest> attributeChanges, int tenantId, int userId, string appid);
        Task ServiceOnboardingData(OnboardingRequestPayload payload, int tenantId, int userId);
        Task<List<OnboardingRequest>> getDataRequestOnBoardingAsync(string status);
        Task<string> ProcessOnboardingRequestAsync(OnboardingRequest request);

        Task UpdateConsumerOnboadingOperation(string AccountId);

        #endregion  Async Methods

        OperationResults<List<WfmRecord>> UpdateKnoToWfm(string data, int userId);
        Task<WfmApprovalResponse> GetL1L2ApprovalStatus();
        Task<WfmApprovalResponse> GetL1L2ApprovalStatusMonthly(DateOnly fromDate, DateOnly toDate);
        AmispResponse AddInitialMasterMSEDCL(RequestContext requestContext, string operationName, Dictionary<string, object> parameters);

        DataTable GetInitialMasterSyncRJList(string searchText);
        BulkUpdateResponse BulkInsertConsumerDetails(IFormFile file);
        BulkUpdateResponse BulkUpdateConsumerDetails(IFormFile file);

        DataTable GetFailedSyncData(string fromDate, string toDate, int batchSize);

        Task<List<JVVNL_NSCDetails>> GetNSCFailedByConsumerNoAsync(string ConsumerNO);
        void SendToExternalApi(MeterInstallationModel request);
        OperationResults<List<WFMRecord_initialsync>> WFMInternalSync(string AMISPCode,string data, int userId);

        OperationResults<List<CSPDCLResponse>> WFMInternalSync_CSPDCL(string AMISPCode, string data, int userId);
        OperationResults<List<KnoUpdateResponse>> WFMknoUpdateSync(string data, int userId);
    }
}
