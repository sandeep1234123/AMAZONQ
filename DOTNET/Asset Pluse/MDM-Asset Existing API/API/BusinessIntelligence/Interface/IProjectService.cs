using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface IProjectService: IBaseApplicationService
    {
        DataSet Get(string projectName);
        DataTable GetAvailableMeters(string projectName, string workType);
        DataTable GetAllocatedMeters(string projectName, string companyName, string workType);
        DataTable Search(RangeRequest request);
        DataTable Select();

        //Dashboard
        DataSet GetDashboard(string projectName);
        DataTable MeterStatusWiseLongevityDetails(string projectName, string meterStatus, Dictionary<string, string> longevity);
        DataTable MeterTypeWiseLongevityDetails(string projectName, string meterStatus, string phase, string ctwc);
        DataTable ManufactureWiseLongevityDetails(string projectName, string meterStatus, string manufacture);
        DataTable VandorLongevityDetails(string projectName, string vendor, string workType, Dictionary<string, string> longevity);
        DataTable GetProjectMeterAvailabilityWiseMeterTypes(string projectName);
        DataTable GetProjectMeterAvailabilityWiseManufacture(string projectName);
        public Task<JioDashboardResponse> GetJioDashboardAsync(string fromdate, string todate);
        public Task<JioRequestResponse> GetJioRequestsAsync(string fromdate, string todate, string status, string search, int page, int pageSize);
        //Dashboard

        MetersAllocationEligibility GetMeterEligibilityForAllocation(MetersToAllocate metersToAllocate);
        DataTable AllocateMeters(Dictionary<string, string> meters, Vendor vendor);
    }
}
