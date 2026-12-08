using Genus.IoT.Essentials.DataStructures;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;


namespace Providers.Repository.Interfaces
{
    public interface IDeviceRepository
    {
        Task<object> InstallDeviceAsync(DeviceInstallationRequest request);
        DataTable TotalGateway();
        DataTable TotalNSC();
        DataTable TotalNSCJhatpat();
        DataTable TotalNSCTOWFM();
        DataTable TotalInitialMaster();
        DataTable TotalInitialMasterSMTOSM();
        DataTable TotalMI();
        DataTable TotalInitialMasterSync();
        DataTable GetGatewayList(string deviceType,string fromDate);
        DataTable GetNSCList(string deviceType);
        DataTable GetMCOList(string deviceType);
        DataTable GetMIList(string deviceType);
        DataTable GetInitialMasterSyncList(string deviceType);
        DataTable DownloadGatewayList();
    }
}
