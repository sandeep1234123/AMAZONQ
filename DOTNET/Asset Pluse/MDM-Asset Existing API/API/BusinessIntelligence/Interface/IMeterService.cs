using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Common.Data;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IMeterService : IBaseApplicationService
    {
        DataSet Get(string meterNumber);
        DataTable Search(RangeRequest request);
        DataTable GetMeterStatusHistory(string meterNumber);

        DataTable ProjectName(RangeRequest request);
        string GetMeterStatus(string meterNumber);
        MeterStatusResult? GetMeterStatusCondition(string meterNumber);
        string checkMeterCreatedby(string meterNumber);
        Task<ApiResponses> ProcessMeterStatusBatchAsync(List<MeterStatusDto> request);
    }
}
