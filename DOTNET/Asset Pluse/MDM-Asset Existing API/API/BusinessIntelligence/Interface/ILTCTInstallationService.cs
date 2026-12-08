using Genus.IoT.Essentials.DataStructures;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface ILTCTInstallationService : IBaseApplicationService
    {
        DataSet GetDetails(string meterNumber);

        DataTable SearchLTCTInstallated(RangeRequest request);
    }
}
