using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.DTOs.Request;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Collections.Generic;
using System.Text.Json;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web.Views;
using Genus.IoT.Essentials.Extensions;
using System;
using System.Globalization;
using BusinessIntelligence.MyProvider.Data;
using Providers.Repository.Data.DTOs.Enum;
using System.Linq;
using System.Text.RegularExpressions;
using System.IO;
using BusinessIntelligence.Helpers;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Response;
using BusinessIntelligence.WorkFlowMapping;
using Microsoft.AspNetCore.Authorization;
using BusinessIntelligence.Configuration;
using Microsoft.Extensions.Options;
using WS_NotificationService.Interfaces;
using Providers;
using Providers.Utility;

namespace API.Controllers
{
    //[Authorize]
    public partial class ProjectController : BaseAssetMgmtController
    {
        private readonly IProjectService service;
        private readonly ApplicationUser user;
        private readonly ILogger<ProjectController> logger;
        private readonly IExcelHelper spreadsheet;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;

        public ProjectController(IProjectService projectService, IExcelHelper spreadsheet, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<ProjectController> logger)
        : base(projectService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = projectService;
            this.user = user;
            this.spreadsheet = spreadsheet;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects")]
        [Route("api/AssetMgmt/Projects/{projectName}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string projectName, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(projectName))
            {
                DataSet dataset = service.Get(projectName);
                View view = BuildProjectDetailView(dataset);
                response = base.PackageAsOkResponse(null, view);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownload(request, download, format);
            }

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpPost]
        [Route("api/AssetMgmt/Projects/New")]
        public IActionResult Add([FromBody] PostRequest<Project> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/Select")]
        public IActionResult Select()
        {
            IActionResult response = null;
            DataTable dataTable = service.Select();
            response = base.PackageAsOkResponse("", dataTable);

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/{projectName}/AvailableMeters")]
        public IActionResult AvailableMeters([FromRoute] string projectName, [FromQuery] string vendorType)
        {
            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(vendorType))
            {
                string parameter = string.IsNullOrEmpty(projectName) ? "projectName" : "vendorType";
                throw new System.ArgumentNullException(parameter);
            }

            DataTable dataTable = service.GetAvailableMeters(projectName, vendorType);

            return base.PackageAsOkResponse(projectName, BuildAvailableMetersView(dataTable));
        }

        [HttpGet]
        [Route("api/AssetMgmt/Projects/{projectName}/AllocatedMeters")]
        public IActionResult AllocatedMeters([FromRoute] string projectName, [FromQuery] string companyName, [FromQuery] string vendorType)
        {
            if (string.IsNullOrEmpty(projectName) || string.IsNullOrEmpty(vendorType) || string.IsNullOrEmpty(companyName))
            {
                string parameter = string.IsNullOrEmpty(projectName) ? "projectName" : string.IsNullOrEmpty(vendorType) ? "vendorType" : "companyName";
                throw new System.ArgumentNullException(parameter);
            }

            DataTable dataTable = service.GetAllocatedMeters(projectName, companyName, vendorType);
            return base.PackageAsOkResponse(projectName, dataTable);

        }

        [HttpPost]
        [Route("api/AssetMgmt/Projects/{projectName}/AllocateMeters")]
        public IActionResult AllocateMeters([FromRoute] string projectName, [FromForm] VendorMeterAllocation request)
        {
            IActionResult response = null;
            object responseData = null;
            OperationStatus operationStatus = OperationStatus.Success;


            if (request is null || string.IsNullOrWhiteSpace(projectName) || string.IsNullOrWhiteSpace(request.ProjectVendor.CompanyName) || string.IsNullOrWhiteSpace(request.ProjectVendor.WorkType))
            {
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: request/projectName/companyName/workType");
            }

            MetersToAllocate metersToAllocate = new MetersToAllocate
            {
                MeterNumbers = ExtractMeterNumbersForAllocation(request),
                ProjectName = projectName,
                ProjectVendor = request.ProjectVendor,
                SelectedMeterType = request.SelectedMeterType
            };

            if (metersToAllocate.MeterNumbers.Count == 0)
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "MeterNumber is required" }); //TODO
            }

            MetersAllocationEligibility metersEligibilityDistribution = service.GetMeterEligibilityForAllocation(metersToAllocate);

            if (metersEligibilityDistribution.IneligibleMeters is not null)
            {
                responseData = metersEligibilityDistribution;
                operationStatus = OperationStatus.ValidationFailure;
            }
            else
            {
                responseData = service.AllocateMeters(metersEligibilityDistribution.EligibleMeters, metersToAllocate.ProjectVendor);
                operationStatus = OperationStatus.Success;
            }

            response = base.PackageAsOkResponse(request, responseData, operationStatus);

            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/Projects/{projectName}/AllocateEligibleMeters")]
        public IActionResult AllocateEligibleMeters([FromBody] EligibleMetersToAllocate request)
        {
            if (request is null && request.Data?.EligibleMeters?.Count <= 0)
            {
                string parameter = request is null ? "request" : request.Data is null ? "request.data" : "request.data.EligibleMeters";
                throw new ArgumentNullException($"Value cannot be null. Parameter name: {parameter}");
            }

            DataTable responseData = service.AllocateMeters(request.Data.EligibleMeters, request.RequestDetails.ProjectVendor);

            return base.PackageAsOkResponse(request, responseData);
        }

        [HttpPost]
        [Route("api/AssetMgmt/Projects/Update")]
        public IActionResult Update([FromBody] PostRequest<Project> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }

        [HttpDelete]
        [Route("api/AssetMgmt/Projects/{projectName}")]
        public IActionResult Delete([FromRoute] string projectName)
        {
            if (string.IsNullOrEmpty(projectName))
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "ProjectName is required" });
            }

            return base.DeleteResource(new Project { ProjectName = projectName});
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn projectName = dataTable.Columns["ProjectName"];
                projectName.SetOrdinal(0);
                projectName.SetIsLink(true);
                projectName.SetRoute("ViewProject");

                dataTable.Columns["Rfp"].SetIsFileDownload(true);
                dataTable.Columns["CreatedDate"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns["CreatedDate"].SetFormat("DateTime");

                dataTable.Columns.Add("StartDate", typeof(string));
                dataTable.Columns.Add("StartDeviation", typeof(string));
                dataTable.Columns.Add("CompletionDate", typeof(string));
                dataTable.Columns.Add("CompletionDeviation", typeof(string));
                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                var projectType = masterDataConfiguration.GetmasterData("ProjectType");

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["Nature"] = projectType?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Nature")).Value;
                    DateTime? plannedStartDate = dr.ReadNullableDateTime("PlannedStartDate");
                    DateTime? actualStartDate = dr.ReadNullableDateTime("ActualStartDate");
                    DateTime? plannedEndDate = dr.ReadNullableDateTime("PlannedEndDate");
                    DateTime? actualEndDate = dr.ReadNullableDateTime("ActualEndDate");

                    dr["StartDate"] = $"{ProjectDates(plannedStartDate)} | {ProjectDates(actualStartDate)}";
                    dr["CompletionDate"] = $"{ProjectDates(plannedEndDate)} | {ProjectDates(actualEndDate)}";
                    dr["StartDeviation"] = "N/A";
                    dr["CompletionDeviation"] = "N/A";

                    if (plannedStartDate != null && actualStartDate != null)
                    {
                        dr["StartDeviation"] = $"{(((DateTime)plannedStartDate).Date - ((DateTime)actualStartDate).Date).TotalDays}";
                    }
                    else if (plannedStartDate != null && actualStartDate == null && plannedStartDate < DateTime.Now.Date)
                    {
                        dr["StartDeviation"] = $"{(((DateTime)plannedStartDate).Date - DateTime.Now.Date).TotalDays}";
                    }

                    if (plannedEndDate != null && actualEndDate != null)
                    {
                        dr["CompletionDeviation"] = $"{(((DateTime)plannedEndDate).Date - ((DateTime)actualEndDate).Date).TotalDays}";
                    }
                    else if (plannedEndDate != null && actualEndDate == null && plannedEndDate < DateTime.Now.Date)
                    {
                        dr["CompletionDeviation"] = $"{(((DateTime)plannedEndDate).Date - DateTime.Now.Date).TotalDays}";
                    }
                }

                dataTable.Columns["StartDate"].SetOrdinal(dataTable.Columns["PlannedStartDate"].Ordinal);
                dataTable.Columns["StartDeviation"].SetOrdinal(dataTable.Columns["ActualStartDate"].Ordinal);

                dataTable.Columns["CompletionDate"].SetOrdinal(dataTable.Columns["PlannedEndDate"].Ordinal);
                dataTable.Columns["CompletionDeviation"].SetOrdinal(dataTable.Columns["ActualEndDate"].Ordinal);

                dataTable.Columns["StartDeviation"].SetFormat("Absolute");
                dataTable.Columns["CompletionDeviation"].SetFormat("Absolute");
                dataTable.Columns.Remove("PlannedStartDate");
                dataTable.Columns.Remove("ActualStartDate");
                dataTable.Columns.Remove("PlannedEndDate");
                dataTable.Columns.Remove("ActualEndDate");

                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 1;


                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                actions.Add(new Actions { Label = "Allocation", ActionName = "Allocation" });
                actions.Add(new Actions { Label = "Delete", ActionName = "Del" });
                actions.Add(new Actions { Label = "Dashboard", ActionName = "Dashboard" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }

        protected DataTable BuildAvailableMetersView(DataTable dataTable)
        {
            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("Quantity", typeof(string));

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["Quantity"] = $"{dr.ReadInteger("AvailableMetersCount")}/{dr.ReadInteger("TotalMeters") }";
                }

                dataTable.Columns.Remove("AvailableMetersCount");
                dataTable.Columns.Remove("TotalMeters");
            }

            return dataTable;
        }

        protected ProjectView BuildProjectDetailView(DataSet dataSet)
        {
            ProjectView view = new ProjectView();
            if (dataSet != null && dataSet.Tables != null && dataSet.Tables.Count > 0)
            {
                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";
                DataRow project = dataSet.Tables[0].Rows[0];
                view.ProjectName = project.ReadString("ProjectName");
                view.NickName = project.ReadString("NickName");
                view.PlannedStartDate = project.ReadNullableDateTime("PlannedStartDate");
                view.ActualStartDate = project.ReadNullableDateTime("ActualStartDate");
                view.PlannedEndDate = project.ReadNullableDateTime("PlannedEndDate");
                view.ActualEndDate = project.ReadNullableDateTime("ActualEndDate");
                view.Nature = project.ReadString("Nature");
                view.Rfp = project.ReadString("Rfp");
                view.TotalQuantity = project.ReadInteger("TotalQuantity");
                view.CreatedDate = project.ReadDateTime("CreatedDate");

                DataTable venders = dataSet.Tables.Count > 1 ? dataSet.Tables[1] : null;
                var vendorType = masterDataConfiguration.GetmasterData("VendorType");

                foreach (DataRow vendor in venders?.Rows)
                {
                    vendor["WorkType"] = vendorType.GetFindFirstOrDefault(x => x.Key == vendor.ReadString("WorkType")).Value;
                    vendor["CreatedDate"] = Convert.ToDateTime(vendor["CreatedDate"]).ToString(shortDatePattern, CultureInfo.InvariantCulture);
                }

                view.ProjectVendor = venders;
                view.ProjectMeterType = dataSet.Tables.Count > 2 ? dataSet.Tables[2] : null;
            }
            return view;
        }

        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                var projectType = masterDataConfiguration.GetmasterData("ProjectType");
                int indexer = 1;

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["Nature"] = projectType?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Nature")).Value;
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"Project" };

                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["CreatedDate"].DataType = typeof(DateTime);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["ProjectName"].ColumnName = "Project Name";
                dataTable.Columns["NickName"].ColumnName = "Nick Name";
                dataTable.Columns["Nature"].ColumnName = "Project Type";
                dataTable.Columns["StartDate"].ColumnName = "Start Date(Planned|Actual)";
                dataTable.Columns["StartDeviation"].ColumnName = "StartDeviation";
                dataTable.Columns["CompletionDate"].ColumnName = "Completion Date (Planned | Actual)";
                dataTable.Columns["CompletionDeviation"].ColumnName = "Completion Deviation(In Days)";
                dataTable.Columns["TotalQuantity"].ColumnName = "Total Quantity";
                dataTable.Columns["Rfp"].ColumnName = "Rfp";

                downloadView.Data = dataTable;
            }

            return downloadView;
        }

        private string ProjectDates(DateTime? date)
        {
            string datetime = null;
            string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

            if (date == null)
            {
                datetime = "--";
            }
            else
            {
                datetime = Convert.ToDateTime(date).ToString(shortDatePattern, CultureInfo.InvariantCulture);
            }

            return datetime;
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            RangeRequest rangeRequest = null;

            int? start = null;
            int? end = null;
            int? totalRecords = null;
            Dictionary<string, string> search = null;
            Dictionary<string, object> filters = null;

            if (string.IsNullOrWhiteSpace(base64JsonString))
            {
                start = 1;
                end = 20;
                filters = new Dictionary<string, object>() {
                    { "createdDateFrom", System.DateTime.Now.Date.AddDays(-60)},
                    { "createdDateTo",  System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                };

                rangeRequest = base.BuildRangeRequest(null, start, end, totalRecords, search, filters);
            }
            else
            {
                rangeRequest = base.BuildRangeRequest(base64JsonString);
                ExtractDateFilters(rangeRequest.Filters);
            }

            return rangeRequest;
        }

        private RangeRequest BuildRangeSearchRequest(string base64JsonString)
        {
            RangeRequest rangeRequest = null;

            rangeRequest = base.BuildRangeRequest(base64JsonString);
            rangeRequest.Start = 1;
            rangeRequest.End = 10;

            logger.LogInformation($"Search - {JsonSerializer.Serialize(rangeRequest)}");

            ExtractDateFilters(rangeRequest.Filters);

            return rangeRequest;
        }

        private List<string> ExtractMeterNumbersForAllocation(VendorMeterAllocation request)
        {
            List<string> meterAllocation = new List<string>();

            if (!string.IsNullOrEmpty(request.MetersToAllocate?.MetersList?.Replace(" ", "")))
            {
                var meters = request.MetersToAllocate.MetersList.Replace(" ", "").Split(',').ToList();
                meterAllocation.AddRange(meters);
            }

            if (!string.IsNullOrEmpty(request.MetersToAllocate?.MeterNumberRange?.Start) && !string.IsNullOrEmpty(request.MetersToAllocate?.MeterNumberRange?.End))
            {
                string startValue = request.MetersToAllocate?.MeterNumberRange?.Start;
                string endValue = request.MetersToAllocate?.MeterNumberRange?.End;

                Match prefixMatch = Regex.Match(startValue, @"^([A-Za-z]+)");
                string prefix = prefixMatch.Success ? prefixMatch.Value : "";

                // Find the common suffix using regular expressions
                Match suffixMatch = Regex.Match(startValue, @"([A-Za-z]+)$");
                string suffix = suffixMatch.Success ? suffixMatch.Value : "";

                // Extract the numeric part from the start and end values
                int startNumber = 0;
                int endNumber = 0;
                int.TryParse(Regex.Match(startValue, @"\d+").Value, out startNumber);
                int.TryParse(Regex.Match(endValue, @"\d+").Value, out endNumber);

                // Generate the sequence of values
                for (int number = startNumber; number <= endNumber; number++)
                {
                    string currentValue = prefix + number.ToString() + suffix;
                    meterAllocation.Add(currentValue);
                }
            }

            if (request.MetersToAllocate?.ImportedFile?.Length > 0)
            {
                using (var bits = new MemoryStream())
                {
                    request.MetersToAllocate.ImportedFile.CopyTo(bits);
                    var base64 = new MemoryStream(Convert.FromBase64String(Convert.ToBase64String(bits.ToArray())));

                    var isvalied = spreadsheet.LoadDocument(base64);
                    if (isvalied)
                    {
                        var meters = spreadsheet.ConvertSpreadsheetToDataTable(spreadsheet);

                        foreach (DataRow meter in meters.Rows)
                        {
                            if (!string.IsNullOrWhiteSpace(Convert.ToString(meter[0])))
                            {
                                meterAllocation.Add(Convert.ToString(meter[0]));
                            }
                        }
                    }
                }
            }

            return meterAllocation;
        }
    }
}
