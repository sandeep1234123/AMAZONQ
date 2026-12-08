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
    public interface IProjectMeterTypesRepository
    {
        DataTable GetProjectMeterTypes(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID);
        DataTable GetProjectMeterTypesDetails(int projectId, int tenantID, int userID);
        int AddProjectMeterTypes(ProjectMeterTypes projectMeterTypes, int tenantID, int userID);
        void UpdateProjectMeterTypes(int projectId, ProjectMeterTypes projectMeterTypes, int tenantID, int userID);
        DataTable SearchProjectMeterTypes(int projectId, int tenantID, int userID);

    }
}
