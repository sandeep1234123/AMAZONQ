using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System.Collections.Generic;
using System.Data;

namespace Providers.Repository.Interfaces
{
    public interface ISyncMeterRepository
    {
        DataSet GetSyncMeterDashboard();
        DataTable DownloadConsumerSyncRemarksDetails();
        DataTable GetDTSyncRemarksDetails();
        DataTable GetFeederSyncRemarksDetails();
    }
}
