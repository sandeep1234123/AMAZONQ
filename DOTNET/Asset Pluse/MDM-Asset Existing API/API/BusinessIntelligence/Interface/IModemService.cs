using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IModemService : IBaseApplicationService
    {
        DataSet Get(string modemNumber);
        DataTable Search(RangeRequest request);
        DataTable GetModemStatusHistory(string modemNumber);
        string GetModemStatus(string modemNumber);
    }
}
