using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;


namespace Providers.Repository.Interfaces
{
    public interface ISapRequestRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetSapRequestsByAppIds(List<string> appIds);
        void UpdateSapRequestStatus(string bpNumber, string messageId, string status, bool sapSuccess, string httpStatus, string errorMessage);
        SapDbConfiguration GetSapConfiguration(string configKey);
        public bool Update(SapRequest sapRequestDetails, int tenantID, int userID);
        void UpdateMeterInstallationSyncStatus (   string bpNumber,
    bool isSuccess,
    string remarks,
    string meterNumber = null);
    }
}
