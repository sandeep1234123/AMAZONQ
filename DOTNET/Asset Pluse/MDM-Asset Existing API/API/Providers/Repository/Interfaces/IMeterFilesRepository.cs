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
    public interface IMeterFilesRepository
    {
        DataTable GetMeterFiles(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID);
        DataTable GetMeterFilesDetails(string DlvryChlnNo, int tenantID, int userID);
        int AddMeterFiles(MeterFiles MeterFilesDetails, int tenantID, int userID);
        void UpdateMeterFiles(string DlvryChlnNo, MeterFiles MeterFilesDetails, int tenantID, int userID);
        DataTable SearchMeterFiles(string DlvryChlnNo, int tenantID, int userID);
    }
}
