using System.Data;
using BusinessIntelligence.MyProvider.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface ISyncMeterService : IBaseApplicationService
    {
        DataSet GetSyncMeterDashboard();
        DataTable DownloadConsumerSyncRemarksDetails();
        DataTable GetDTSyncRemarksDetails();
        DataTable GetFeederSyncRemarksDetails();
    }
}
