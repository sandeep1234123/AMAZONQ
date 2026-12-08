using System.Collections.Generic;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IHTCTInstallationService : IBaseApplicationService
    {
        DataSet GetDetails(string meterNumber);

        DataTable SearchHTCTInstallated(RangeRequest request);
    }
}
