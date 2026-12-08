using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;

namespace BusinessIntelligence.Interface
{
    public interface ISapRequestService : IBaseApplicationService
    {
        DataSet Get(string meterNumber);
        DataTable Search(RangeRequest request);
        DataSet ProcessAppIds(List<string> appIds);
    }
}
