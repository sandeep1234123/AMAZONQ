using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Providers.Common.Data;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IBulkImportRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetBulkImportLogList(RangeRequest rangeRequest, bool isCountRequired);
        DataTable GetBulkImportLogListForMeterByLogId(int logid);

        DataTable GetImportFile(string status, string fileName = null);
        BooleanResponse SaveAssetsData(string query, DataTable parameters);
        int InsertBulkLogs(string fileName, string filePath, string actionName, string status, string remark, DateTime? startDate, DateTime? endDate, int tenantID, int userID);
        int UpdateBulkdata(string fileName, string filePath, string actionName, string status, string remark, DateTime? startDate, DateTime? endDate, DateTime? createdDate, int tenantID, int userID);
        int UpdateImportFileStatus(string fileName, string filePath, string actionName, string status, string remark, DateTime? createdDate);
        void PostMeterCreation(int bulkUploadId, string status);
        void PostModemCreation(int bulkUploadId, string status);
        DataTable Search(RangeRequest rangeRequest, int tenantID, int userID, bool isDebuggingEnabled = false);

        Task<List<object>> InsertbulkMeter(string spName, string meters, string clientIp);
    }
}
