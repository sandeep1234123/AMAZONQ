using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Http;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IInitialMasterRepository
    {
        string Add(InitialMasterSync initialMasterDetails, int tenantID, int userID);
        Task<string> AddAsync(InitialMasterSync installationDetails, int tenantID, int userID);
        string AddConversionDetails(ConversionDetails conversionDetails, int tenantID, int userID);
        string AddSMToSM(InitialMasterSyncSM initialMasterDetails, int tenantID, int userID);
        string AddInitialMasterSyncRJ(InitialMasterSync_RJ installationDetails, int tenantID, int userID, bool IsUpdateRequired);
        string AddInitialMasterSyncRJNonSmartOldMeter(InitialMasterSync_RJ installationDetails, int tenantID, int userID, bool IsUpdateRequired, bool isSmartMeter);
        string UpdateInitialMasterWithAssetRJ(InitialMasterSync_RJ installationDetails, int tenantID, int userID);
        //string UpdateInitialMaster(InitialMasterSync initialMasterDetails, int tenantID, int userID);       
        (bool, string) AddAttributeChange(AttributeChange installationDetails, int tenantID, int userID);
        (bool, string) MultiplyingFactorSync(MultiplyingFactorSync installationDetails, int tenantID, int userID);
        DataTable GetAccountID(string accountid, int tenantID, int userID, bool isDebuggingEnabled = false, string optionalParam = null, string[] transactions = null);
        DataTable GetInitialMasterRJMeterNo(string mtrno, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetAccountIDAC(string accountid, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetConsumerRegistrations(List<string> RegisterIDs);
        DataTable GetConsumerRegistrations_MSEDCL(List<string> RegisterIDs);
        (bool, string) UpdateInitialMasterOperation(int userID, string AccountId);
        void UpdateInitialMasterSyncStatusWithOtherSystem(string accountId, int userID, string status, string response);
        Task UpdateInitialMasterSyncStatusWithOtherSystemAsync(string accountId, int userID, string status, string response);
        void UpdateInitialMasterSyncStatusWithOtherSystemRJ(string accountId, int userID, string status, string response);
        //void UpdateInitialMasterSyncRJStatusWithOtherSystem(string accountId, int userID, string status, string response);
        void UpdateInitialMasterSyncStatusWithMSEDCL(string RequestId, int userID);
        DataTable GetMIShareData();
        DataTable GetMISMtoSMShareData();
        DataTable GetRequestID_MSEDCL(string requestid);
        string AddInitialMaster_MSEDCL(InitialMaster_MSEDCL initialMasterDetails, int tenantID, int userID);
        void BulkExportInitialMasterStatus(string fileName, List<string> meterList);
        void BulkExportInitialMasterSMStatus(string fileName, List<string> meterList);
        string AssetCallServices(string accountID, string meternumber);
        public DataTable SOMCallServicesAsync(string meternumber, string type, string changevalue);
        string SyncMFinAsset(string accountID, string meternumber);
        InitialMasterSync GetInitialMasterSync(string accountID, string meterNumber);
        bool IsMeterNumberExists(string meterNo, string consumerNo, DataLibraryHelper dataLibrary);
        bool IsRequestIdExists(string requestId);
        bool TransactionIdExists(string requestId);
        Task<bool> IsRequestIdExistsAsync(string requestId);
        bool IsTranscationIdExists(string requestId);
        bool IsRequestIdExistsInSM(string requestId);
        public bool CheckMeterExists(string meterNumber, string accountId);
        bool IsMeterNumberExists(string meterNo, string consumerNo);
        Task<bool> IsMeterNumberExistsAsync(string meterNo, string consumerNo);
        bool IsTokanIdExists(string transactionID, string meterNo, string consumerNo, out bool IsUpdateRequired);
        string SourceNSCMeterNumberExists(string meterNo);
        Task<string> SourceNSCMeterNumberExistsAsync(string meterNo);
        string GetConsumerNumberNSCMeterNumberExists(string meterNo);
        Task<string> GetConsumerNumberNSCMeterNumberExistsAsync(string meterNo);
        string UpdateInitialMasterWithAsset(InitialMasterSync installationDetails, int tenantID, int userID);
        Task<string> UpdateInitialMasterWithAssetAsync(InitialMasterSync installationDetails, int tenantID, int userID);
        Task<string> SaveDataOnboardingAsync(OnboardingRequest request, int tenantId, int userId);

        //void RetryFailedRecords(string changeType);
        Task<IEnumerable<NFMSRecord>> GetActiveNFMSRecordsAsync();
        Task LogCommunicationAsync(CommunicationLog log);
        List<string> GetAllConsumers();
        void UpdateOnboardingStatus(string accountNo);
        bool ISOnbordingRequestIdExists(long requestId);
        public bool ISOnboradingCheckMeterExists(string meterNumber, string accountId);
        Task SaveToDbAsync(string transactionId, string requestPayload, string responsePayload, string ChangeType);
        Task SaveToDbWFMKNOAsync(string transactionId, string requestPayload, WfmRecord wfmRecord, string ChangeType, string status);
        Task<List<CommunicationLog>> GetPendingRequestsRepositoryAsync(string changeType, string status);
        Task UpdateStatusRepositoryAsync(int Id, string status, string responsePayload, bool isRequired = true);
        Task<string> SaveDataAttributeChangeAsync(AttributeChangeRequest installationDetails, int tenantId, int userId);
        Task<List<OnboardingRequest>> GetOnbordingRequestsRepositoryAsync(string status);
        Task UpdateMeterInstallationAsync(MeterInstallation meterInstallation);
        Task UpdateMeterAsync(Meter meter);
        Task UpdateConsumerOnboadingRepositoryAsync(string AccountId);
        int AddPN33Consumer(PN33ConsumerSync consumerDetails, int tenantID, int userID);
        string UpdatePN33ConsumerAssets(PN33ConsumerSync consumerDetails, string consumerNo);
        bool IsConsumerExistsInPN33(string consumerNo);
        Task<List<dynamic>> GetMcoStatusAsync();
        Task<List<dynamic>> GetMcoStatusAsyncMonthly(DateOnly fromDate, DateOnly toDate);

        Task<bool> UpsertAsync(MeterinstallationParameter MIParameter);

        Task<List<CommonParameterRequest>> ProcessGetAllAsync(string status);
        DataTable GetInitialmasterSyncRJList(string searchText);

        DataTable GetFailedSyncData(string fromDate, string toDate, int attemptCount, int batchSize, int bufferMins); 
        BulkUpdateResponse BulkInsertConsumerDetails(IFormFile file);
        DataTable GetFailedSyncData(string fromDate, string toDate, int batchSize); 
        
        int SaveNSCLog(string requestJson, string responseJson, bool isSuccess, long applicationId);
        BulkUpdateResponse BulkUpdateConsumerDetails(IFormFile file);
        Task<List<JVVNL_NSCDetails>> GetNSCFailedByConsumerNoAsync(string consumerNo);
       
        Task<List<IncrementalCommonParameters>> GetData(string AMISPCode);
        Task<List<UPPCLRequestknoUpdateParameters>> GetDataknoUpdate();
        Task<bool> InsertIntegrationSyncLogAsync(List<UPPCLRequestParameters> requests);
        Task<bool> InsertknoUpdateLogAsync(List<UPPCLRequestknoUpdateParameters> requests);

        Task<int> SaveToDbWFMInitialAsync(string AMISPCode, string transactionId, string requestPayload, string responsepayload, string ChangeType, string status);
        Task<int> SaveToDbWFMknoUpdateAsync(string transactionId,string accountid, string requestPayload, string responsepayload, string ChangeType, string status);
        public Task<bool> SaveLoadExtensionTicket(string requestId, string meterNo, string requestPayload, string responsePayload, string status, string httpStatusCode);
    }
}
