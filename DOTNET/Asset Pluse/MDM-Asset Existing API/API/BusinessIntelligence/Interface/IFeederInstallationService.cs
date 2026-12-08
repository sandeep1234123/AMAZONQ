using System.Collections.Generic;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IFeederInstallationService : IBaseApplicationService
    {
        DataSet GetDetails(string meterNumber);

        DataTable SearchFeederInstallated(RangeRequest request);
    }
}
