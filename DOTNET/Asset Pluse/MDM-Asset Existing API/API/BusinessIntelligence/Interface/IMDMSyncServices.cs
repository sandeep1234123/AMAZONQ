using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IMDMSyncServices
    {
        Task<bool> ProcessMeterRemoveDataAsync(string meterId);
        Task<bool> ProcessMeterAddDataAsync(string meterId);
        Task<bool> ProcessMeterUpdateDataAsync(string meterId);
        Task<bool> ProcessMeterRepalceDataAsync(string meterId);

    }
}
