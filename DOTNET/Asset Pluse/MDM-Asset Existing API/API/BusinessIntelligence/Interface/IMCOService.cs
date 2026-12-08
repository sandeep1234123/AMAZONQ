using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IMCOService : IBaseApplicationService
    {
        DataSet Get(string meterNumber);
        DataSet GetMCOresyncbymeternumber(string meterNumber);
        DataSet GetErrorFile(string meterNumber);
        DataTable Search(RangeRequest request);
        DataTable SearchMCOResync(RangeRequest request);
        DataTable SearchSM(RangeRequest request);
        DataTable GetMeterStatusHistory(string meterNumber);
        string GetMeterStatus(string meterNumber);
        MCOCountResponse GetMCOCounts();
        Task<bool> ImportLatestExcelAsync();
        Task<string> ExportInitialMasterLast24HoursAsync();
        Task<string> ExportInitialMasterSMLast24HoursAsync();
        Task<bool> ImportLatestExcelAsyncSM();
        bool BulkUpdateSyncStatus(List<string> accountIds);
        bool BulkUpdateSyncStatusSM(List<string> accountIds);

        bool UpdateMCOResync(string meterNumber);

    }
}
