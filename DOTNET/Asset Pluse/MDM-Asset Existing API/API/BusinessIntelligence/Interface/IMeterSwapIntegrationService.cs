using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IMeterSwapIntegrationService: IBaseApplicationService
    {
        Task<MeterSwapResponseModel> SaveMeterSwapAsync(MeterSwapRequestModel request);
    }
}
