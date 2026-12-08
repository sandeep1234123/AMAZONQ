using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence.MyProvider
{
    public class ProjectService : BaseApplicationService, IProjectService
    {
        private readonly IProjectRepository repository;
        private readonly IFileService fileService;
        private readonly MeterAllocationWorkFlow meterAllocationWorkFlow;
        private readonly INotificationPublisher notificationPublisher;
        private readonly NotificationConfigurations notificationConfigurations;

        public ProjectService(IProjectRepository projectRepository, IFileService fileService, MeterAllocationWorkFlow meterAllocationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.repository = projectRepository;
            this.fileService = fileService;
            this.meterAllocationWorkFlow = meterAllocationWorkFlow;
            this.notificationPublisher = notificationPublisher;
            this.notificationConfigurations = notificationConfigurations;
        }

        #region Get
        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return repository.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataSet Get(string projectName)
        {
            return repository.Get(projectName, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Search(RangeRequest request)
        {
            return repository.Search(request, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable Select()
        {
            return repository.Select();
        }

        #endregion

        #region Dashboard
        public DataSet GetDashboard(string projectName)
        {
            return repository.GetProjectDashboard(projectName);
        }

        public DataTable MeterStatusWiseLongevityDetails(string projectName, string meterStatus, Dictionary<string, string> longevity)
        {
            DataTable dt = repository.MeterStatusWiseLongevityDetails(projectName, meterStatus, longevity);
            DataTable dataTable = new DataTable();
            dataTable.Columns.Add("Duration", typeof(string));
            dataTable.Columns.Add("DefaultValue", typeof(string));
            dataTable.Columns.Add("Count", typeof(int));
            int count = 0;

            foreach (var kvp in longevity)
            {
                count++;
                dataTable.Rows.Add(kvp.Key, kvp.Value, 0);
                if (longevity.Count == count)
                {
                    dataTable.Rows.Add($"Above {kvp.Key} Days", $"Above {kvp.Key} Days", 0);
                }
            }

            foreach (DataRow dr in dataTable.Rows)
            {
                foreach (DataRow row in dt.Rows)
                {
                    string duration = (string)row["Duration"];
                    int dataCount = row.ReadInteger("Count");

                    if ((string)dr["Duration"] == duration)
                    {
                        dr["Count"] = dataCount;
                    }

                }
            }

            dataTable.Columns.Remove("Duration");
            dataTable.Columns["DefaultValue"].ColumnName = "Duration";

            return dataTable;
        }

        public DataTable MeterTypeWiseLongevityDetails(string projectName, string meterStatus, string phase, string ctwc)
        {
            return repository.MeterTypeWiseLongevityDetails(projectName, meterStatus, phase, ctwc);
        }

        //public DataTable MeterTypeWiseLongevityDetails(string projectName, string meterStatus, string phase, string ctwc, Dictionary<string, string> longevity)
        //{
        //    DataTable dt = repository.MeterTypeWiseLongevityDetails(projectName, meterStatus, phase, ctwc, longevity);

        //    DataTable dataTable = new DataTable();
        //    dataTable.Columns.Add("Duration", typeof(string));
        //    dataTable.Columns.Add("DefaultValue", typeof(string));
        //    dataTable.Columns.Add("Count", typeof(int));
        //    int count = 0;

        //    foreach (var kvp in longevity)
        //    {
        //        count++;
        //        dataTable.Rows.Add(kvp.Key, kvp.Value, 0);
        //        if (longevity.Count == count)
        //        {
        //            dataTable.Rows.Add($"Above {kvp.Key} Days", $"Above {kvp.Key} Days", 0);
        //        }
        //    }

        //    foreach (DataRow dr in dataTable.Rows)
        //    {
        //        foreach (DataRow row in dt.Rows)
        //        {
        //            string duration = (string)row["Duration"];
        //            int dataCount = row.ReadInteger("Count");

        //            if ((string)dr["Duration"] == duration)
        //            {
        //                dr["Count"] = dataCount;
        //            }
        //        }
        //    }

        //    dataTable.Columns.Remove("Duration");
        //    dataTable.Columns["DefaultValue"].ColumnName = "Duration";

        //    return dataTable;
        //}

        public DataTable ManufactureWiseLongevityDetails(string projectName, string meterStatus, string manufacture)
        {
            return repository.ManufactureWiseLongevityDetails(projectName, meterStatus, manufacture);
        }

        public DataTable VandorLongevityDetails(string projectName, string vendor, string workType, Dictionary<string, string> longevity)
        {
            DataTable dt = repository.VendorLongevityDetails(projectName, vendor, workType, longevity);

            DataTable dataTable = new DataTable();
            dataTable.Columns.Add("Duration", typeof(string));
            dataTable.Columns.Add("DefaultValue", typeof(string));
            dataTable.Columns.Add("Count", typeof(int));
            int count = 0;

            foreach (var kvp in longevity)
            {
                count++;
                dataTable.Rows.Add(kvp.Key, kvp.Value, 0);
                if (longevity.Count == count)
                {
                    dataTable.Rows.Add($"Above {kvp.Key} Days", $"Above {kvp.Key} Days", 0);
                }
            }

            foreach (DataRow dr in dataTable.Rows)
            {
                foreach (DataRow row in dt.Rows)
                {
                    string duration = (string)row["Duration"];
                    int dataCount = row.ReadInteger("Count");

                    if ((string)dr["Duration"] == duration)
                    {
                        dr["Count"] = dataCount;
                    }
                }
            }

            dataTable.Columns.Remove("Duration");
            dataTable.Columns["DefaultValue"].ColumnName = "Duration";

            return dataTable;
        }

        public DataTable GetProjectMeterAvailabilityWiseMeterTypes(string projectName)
        {
            return repository.GetProjectMeterAvailabilityWiseMeterTypes(projectName, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public DataTable GetProjectMeterAvailabilityWiseManufacture(string projectName)
        {
            return repository.GetProjectMeterAvailabilityWiseManufacture(projectName, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        #endregion

        #region Add
        protected override bool ValidateAddNewResourceRequest(string operationName, Dictionary<string, Object> parameters)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            Project projectDetails = parameters["Entity"] as Project;

            if (string.IsNullOrWhiteSpace(projectDetails.ProjectName))
            {
                errors.Add("'Project Name' is required");
            }

            if (projectDetails.ProjectMeterTypes.Count == 0)
            {
                errors.Add("'Meter types' are required");
            }

            if (projectDetails.PlannedEndDate != null && projectDetails.PlannedStartDate != null)
            {
                if (projectDetails.PlannedEndDate < projectDetails.PlannedStartDate)
                {
                    errors.Add("'Planned End Date should be greater than or equal to Planned Start Date.'");
                }
            }

            if (projectDetails.ActualEndDate != null && projectDetails.ActualStartDate != null)
            {
                if (projectDetails.ActualEndDate < projectDetails.ActualStartDate)
                {
                    errors.Add("'Actual End Date should be greater than or equal to Actual Start Date.'");
                }
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override string AddNewRequest(RequestContext requestContext, string operation, Dictionary<String, Object> parameters)
        {
            Project projectDetails = parameters["Entity"] as Project;

            if (projectDetails.Rfp != null)
            {
                UploadedFile image = projectDetails.Rfp;
                UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };

                if (projectDetails.Rfp.IsTemporary == true || projectDetails.Rfp.FilePath.ToLower().StartsWith("http://") || projectDetails.Rfp.FilePath.ToLower().StartsWith("https://"))
                {
                    projectDetails.Rfp = fileService.SaveFile(meterimage);
                }
            }

            repository.Add(projectDetails, Context.TenantID, Context.UserID);

            return projectDetails.ProjectName;
        }

        #endregion Add 

        #region Update
        protected override bool ValidateUpdateResourceRequest(Dictionary<string, Object> parameters, string operationName)
        {
            bool isValidRequest = true;
            List<string> errors = new List<string>();

            Project project = parameters["Entity"] as Project;

            if (string.IsNullOrWhiteSpace(project.ProjectName))
            {
                errors.Add("'Project Name' is required");
            }

            if (project.ProjectMeterTypes.Count == 0)
            {
                errors.Add("'Meter types' are required");
            }

            if (project.PlannedEndDate != null && project.PlannedStartDate != null)
            {
                if (project.PlannedEndDate < project.PlannedStartDate)
                {
                    errors.Add("'Planned End Date should be greater than or equal to Planned Start Date.'");
                }
            }

            if (project.ActualEndDate != null && project.ActualStartDate != null)
            {
                if (project.ActualEndDate < project.ActualStartDate)
                {
                    errors.Add("'Actual End Date should be greater than or equal to Actual Start Date.'");
                }
            }

            if (errors.Count > 0)
            {
                throw ServiceValidationException.GetInstance(null, errors.ToArray(), operationName);
            }

            return isValidRequest;
        }

        protected override bool UpdateResource(Dictionary<String, Object> parameters, string operationName)
        {
            Project project = parameters["Entity"] as Project;

            if (project.Rfp != null)
            {
                UploadedFile image = project.Rfp;
                UploadedFileWithUpdatedFileName meterimage = new UploadedFileWithUpdatedFileName { FileName = image.FileName, UpdatedFileName = image.FileName, FilePath = image.FilePath, FileType = image.FileType, IsTemporary = image.IsTemporary };

                if (project.Rfp.IsTemporary == true || project.Rfp.FilePath.ToLower().StartsWith("http://") || project.Rfp.FilePath.ToLower().StartsWith("https://"))
                {
                    project.Rfp = fileService.SaveFile(meterimage);
                }
            }


            return repository.Update(project, Context.TenantID, Context.UserID);
        }

        #endregion

        #region Delete

        protected override (bool, string) DeleteAssociation(Dictionary<string, object> parameters, string operationName)
        {
            Project projectDetails = parameters["Entity"] as Project;

            return repository.DeleteAssociation(projectDetails.ProjectName);
        }

        protected override (bool, string) DeleteResource(Dictionary<string, object> parameters, string operationName)
        {
            Project projectDetails = parameters["Entity"] as Project;

            return repository.DeleteProject(projectDetails.ProjectName);
        }

        #endregion Delete

        #region MetersAllocation

        public DataTable GetAvailableMeters(string projectName, string workType)
        {
            DataTable dataTable = null;

            List<string> elibilityMeterStatuses = meterAllocationWorkFlow.GetElibilityMeterStatuses(workType);

            if (elibilityMeterStatuses.Count > 0)
            {
                dataTable = repository.GetAvailableMeters(projectName, elibilityMeterStatuses, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
            }

            return dataTable;
        }

        public DataTable GetAllocatedMeters(string projectName, string companyName, string workType)
        {
            DataTable dataTable = null;

            List<string> finalMeterStatuses = meterAllocationWorkFlow.GetFinalMeterStatuses(workType);

            if (finalMeterStatuses.Count > 0)
            {
                dataTable = repository.GetAllocatedMeters(projectName, companyName, finalMeterStatuses, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
            }

            return dataTable;
        }

        public DataTable GetAllocatedModems(string projectName, string companyName, string workType)
        {
            DataTable dataTable = null;

            List<string> finalMeterStatuses = meterAllocationWorkFlow.GetFinalMeterStatuses(workType);

            if (finalMeterStatuses.Count > 0)
            {
                dataTable = repository.GetAllocatedModems(projectName, companyName, finalMeterStatuses, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
            }

            return dataTable;
        }

        public MetersAllocationEligibility GetMeterEligibilityForAllocation(MetersToAllocate metersToAllocate)
        {
            List<string> ineligibleMeters = null;
            Dictionary<string, string> eligibleMeters = null;


            List<string> elibilityMeterStatuses = meterAllocationWorkFlow.GetElibilityMeterStatuses(metersToAllocate.ProjectVendor.WorkType);
            DataTable dataTable = repository.GetEligibleMetersForAllocated(metersToAllocate, elibilityMeterStatuses); //TODO Naming
            DataRow[] unavailableMeters = dataTable.Select("MeterStatus is null");
            DataRow[] availableMeters = dataTable.Select("MeterStatus is not null");

            if (unavailableMeters?.Length > 0)
            {
                ineligibleMeters = new List<string>();
                foreach (DataRow dr in unavailableMeters)
                {
                    ineligibleMeters.Add(dr.ReadString("MeterNumber"));
                }
            }

            if (availableMeters?.Length > 0)
            {
                eligibleMeters = new Dictionary<string, string>();
                foreach (DataRow dr in availableMeters)
                {
                    eligibleMeters.Add(dr.ReadString("MeterNumber"), dr.ReadString("MeterStatus"));
                }
            }

            return new MetersAllocationEligibility { EligibleMeters = eligibleMeters, IneligibleMeters = ineligibleMeters };
        }

        public DataTable AllocateMeters(Dictionary<string, string> meters, Vendor vendor)
        {
            DataTable metersNotAllocated = null;

            Dictionary<string, string> allocationMeterStatus = meterAllocationWorkFlow.GetAllocationStatuses(vendor.WorkType);

            foreach (KeyValuePair<string, string> element in meters)
            {
                string finalStatus = meterAllocationWorkFlow.GetFinalMeterStatus(allocationMeterStatus, element.Value);

                try
                {
                    repository.AllocateMeters(vendor.CompanyName, vendor.WorkType, element.Key, finalStatus, Context.TenantID, Context.UserID);
                }
                catch
                {
                    if (metersNotAllocated is null)
                    {
                        metersNotAllocated = new DataTable();
                        metersNotAllocated.Columns.Add("MeterNumber", typeof(string));
                    }

                    metersNotAllocated.Rows.Add(metersNotAllocated.NewRow()[0] = element.Key);
                }
            }

            int metersNotAllocatedCount = metersNotAllocated != null ? metersNotAllocated.Rows.Count : 0;
            NotificationOnAllocateMetersToVendor(new { TotalMeters = meters.Count, MetersAllocated = meters.Count - metersNotAllocatedCount, MetersNotAllocated = metersNotAllocated?.Rows.Count });

            return metersNotAllocated;
        }

        #endregion

        private void NotificationOnAllocateMetersToVendor(object request)
        {
            if (notificationConfigurations.IsNotificationEventActive("Project", "AllocateMetersToVendor"))
            {
                notificationPublisher.Publish(new Notification { Category = "Project", Title = "AllocateMetersToVendor", EventTime = new DateTime(), Parameters = JsonSerializer.Serialize(request) });
            }
        }


        #region JioDashboard
        public async Task<JioDashboardResponse> GetJioDashboardAsync(string fromdate,string todate)
        {
            return await repository.GetJioDashboardAsync(fromdate,todate);
        }
        public async Task<JioRequestResponse> GetJioRequestsAsync(string fromdate,string todate,string status,string search,int page,int pageSize)
        {
            page = page <= 0 ? 1 : page;
            pageSize = pageSize <= 0 ? 20 : pageSize;

            var result = await repository.GetJioRequestsAsync(fromdate,todate,status,search,page,pageSize);

            result.Page = page;
            result.PageSize = pageSize;

            result.TotalPages = result.TotalRecords == 0
                ? 0
                : (int)Math.Ceiling((double)result.TotalRecords / pageSize);

            result.StartRecord = result.TotalRecords == 0
                ? 0
                : ((page - 1) * pageSize) + 1;

            result.EndRecord = result.TotalRecords == 0
                ? 0
                : Math.Min(page * pageSize, result.TotalRecords);

            return result;
        }
        #endregion
    }
}
