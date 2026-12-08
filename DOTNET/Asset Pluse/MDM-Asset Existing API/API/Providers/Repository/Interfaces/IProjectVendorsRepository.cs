using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IProjectVendorsRepository
    {
        DataTable GetProjectVendors(RangeRequest rangeRequest, bool isCountRequired);
        DataTable GetProjectVendorsDetails(int projectId, int vendorId);
        int AddProjectVendors(ProjectVendors projectVendors);
        void UpdateProjectVendors(int projectId, int vendorId, ProjectVendors projectVendors);
        DataTable SearchProjectVendors(int projectId);
    }
}
