using System.Data;
using System.Threading.Tasks;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Common.Data;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IDeviceService : IBaseApplicationService
    {
        Task<ApiResponses> InstallDeviceAsync(DeviceInstallationRequest request);
        DataTable TotalGateway();
        DataTable TotalNSC();
        DataTable TotalNSCJhatpat();
        DataTable TotalNSCTOWFM();
        DataTable TotalMI();
        DataTable TotalInitialMasterSync();
        DataTable TotalInitialMaster();
        DataTable TotalInitialMasterSMTOSM();
    
        DeviceInstallationRequest MapDeviceInstallationRequest(DeviceInstallationRequestDto request);
        DataTable GetGatewayList(string deviceType,string fromDate);
        DataTable GetNSCList(string deviceType);
        DataTable GetMCOList(string deviceType);
        DataTable GetMIList(string deviceType);
        DataTable GetInitialMasterSyncList(string deviceType);
        DataTable DownloadGatewayList();
    }
}
