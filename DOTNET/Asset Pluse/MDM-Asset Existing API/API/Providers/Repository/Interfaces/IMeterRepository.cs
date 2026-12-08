using Genus.IoT.Essentials.DataStructures;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;


namespace Providers.Repository.Interfaces
{
    public interface IMeterRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);

        DataTable ProjectName(
            RangeRequest request,
            int tenantID,
            int userID,
            bool isDebuggingEnabled = false
        );
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(Meter meter, int tenantID, int userID);
        DataTable GetStatusHistory(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string GetMeterStatus(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        MeterStatusResult? GetMeterStatusCondition(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string checkMeterCreatedby(string meterNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        bool Update(Meter meter, int tenantID, int userID);
        bool UpdateMeterFile(string meterNumber, string mtrFileId);
        (bool, string) DeleteAssociation(string meterNumber);
        (bool, string) DeleteMeter(string meterNumber);
        string AddMeterFiles(Meter meter);
        void AddMeterSeals(string meterNumber, List<MeterSeal> meterSeals, int userID);

        Task<bool> UpsertAsync(MeterParameter MeterParameter);
        Task<object> MeterStatusBatchAsync(List<MeterStatusDto> request);
    }
}
