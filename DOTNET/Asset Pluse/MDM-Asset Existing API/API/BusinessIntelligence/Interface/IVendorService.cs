using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IVendorService : IBaseApplicationService
    {
        DataTable Get(string companyname, string workType);
        DataTable Search(RangeRequest request);
    }
}
