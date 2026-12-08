using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;


namespace Providers.Repository.Interfaces
{
    public interface IMCORepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetMCO(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetErrorRecords(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetErrorRecordsSM(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetSm(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet GetMCOresyncbymeternumber(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet GetErrorFile(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SearchMCOResync(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SearchSM(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(Meter meter, int tenantID, int userID);
        DataTable GetStatusHistory(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string GetMeterStatus(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        // bool Update(Meter meter, int tenantID, int userID);
        bool Update(InitialMaster entity, int tenantID, int userID);
        bool UpdateSM(InitialMasterSM entity, int tenantID, int userID);
        DataTable GetInitialMasterLast24Hours();
        DataTable GetInitialMasterSMLast24Hours();
        bool UpdateMeterFile(string meterNumber, string mtrFileId);
        (bool, string) DeleteAssociation(string meterNumber);
        (bool, string) DeleteMeter(string meterNumber);
        string AddMeterFiles(Meter meter);
        void AddMeterSeals(string meterNumber, List<MeterSeal> meterSeals, int userID);
         MCOCountResponse GetMCOCounts();

        //Task InsertAsync(MCO_AccID entity);
        Task InsertAsync(List<MCO_AccID> records);
        Task InsertAsyncSM(List<MCO_AccID> records);
        bool BulkUpdateSyncStatus(List<string> accountIds);
        bool BulkUpdateSyncStatusSM(List<string> accountIds);

        bool UpdateMCOResync(string meterNumber);

    }
}
