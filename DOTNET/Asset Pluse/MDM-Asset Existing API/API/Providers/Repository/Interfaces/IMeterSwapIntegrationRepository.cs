using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;

namespace Providers.Repository.Interfaces
{
    public interface IMeterSwapIntegrationRepository
    {
        Task<MeterSwapResponseModel> SaveMeterSwapAsync(MeterSwapRequestModel request);
        Task<MeterSwapResponseModel> SaveMeterChangeAsync(MeterSwapRequestModel request);
        Task<MeterSwapResponseModel> SaveSingleConsumerAsync(MeterSwapRequestModel request);

        DataTable GetSwappingMeterList(string value, int pageNo, int pageSize);
        DataTable GetOperationList();
    }
}
