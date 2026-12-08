using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IMeterSealsRepository
    {
        DataTable GetMeterSeals(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID);
        DataTable GetMeterSealsDetails(string MtrNo, int tenantID, int userID);
        int AddMeterSeals(MeterSeals MeterSealsDetails, int tenantID, int userID);
        void UpdateMeterSeals(string MtrNo, MeterSeals MeterSealsDetails, int tenantID, int userID);
        DataTable SearchMeterSeals(string MtrNo, int tenantID, int userID);
    }
}
