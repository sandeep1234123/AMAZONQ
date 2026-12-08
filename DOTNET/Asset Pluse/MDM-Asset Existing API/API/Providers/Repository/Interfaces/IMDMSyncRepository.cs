using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IMDMSyncRepository
    {
        DataTable GetMeterDetails(string meterNo);
        DataTable GetReplaceMeterDetails(string meterNo);
        Task MDMS_ADD_API_RepositoryAsync(string requestPayload, string result);
        Task MDMS_Replace_API_RepositoryAsync(string requestPayload, string result);
        Task MDMS_IntegrationStatusAsync(string MeterID);
        Task MDMS_Update_API_RepositoryAsync(string requestPayload, string result);
        Task MDMS_Remove_API_RepositoryAsync(string requestPayload, string result);
        DataTable GetRemoveMeterDetails(string meterNo);
    }
}
