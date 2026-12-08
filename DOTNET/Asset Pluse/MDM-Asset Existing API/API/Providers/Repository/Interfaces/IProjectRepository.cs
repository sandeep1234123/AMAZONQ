using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IProjectRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(Project project, int tenantID, int userID);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable Select();
        DataTable GetProjectMeterAvailabilityWiseMeterTypes(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetProjectMeterAvailabilityWiseManufacture(string projectName, int tenantID, int userID, bool isDebuggingEnabled = false);
        
        DataSet GetProjectDashboard(string projectName);
        DataTable MeterStatusWiseLongevityDetails(string projectName, string meterStatus, Dictionary<string, string> longevity);
        DataTable MeterTypeWiseLongevityDetails(string projectName, string meterStatus, string phase, string ctwc);
        DataTable ManufactureWiseLongevityDetails(string projectName, string meterStatus, string manufacture);
        DataTable VendorLongevityDetails(string projectName, string workType, string vendor, Dictionary<string, string> longevity);

        DataTable GetAvailableMeters(string projectName, List<string> meterAllowedStatuses, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetAllocatedMeters(string projectName, string companyName, List<string> finalMeterStatuses, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetAllocatedModems(string projectName, string companyName, List<string> finalMeterStatuses, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable GetEligibleModemsForAllocated(ModemsToAllocate modemsToAllocate, List<string> eligibleModemStatus);
        DataTable GetEligibleMetersForAllocated(MetersToAllocate metersToAllocate, List<string> eligibleMeterStatus);
        void AllocateMeters(string companyName, string workType, string mtrNo, string finalStatus, int tenantID, int userID);
        void AllocateModems(string companyName, string workType, string mtrNo, string finalStatus, int tenantID, int userID);
        bool Update(Project project, int tenantID, int userID);
        (bool, string) DeleteAssociation(string projectName);
        (bool, string) DeleteProject(string projectName);

        public Task<JioDashboardResponse> GetJioDashboardAsync(string fromdate, string todate);
        public Task<JioRequestResponse> GetJioRequestsAsync(string fromdate, string todate, string status, string search, int page, int pageSize);
    }
}
