using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Mvc;
using Providers.Repository.Data.DTOs.Request;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Collections.Generic;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web.Views;
using Genus.IoT.Essentials.Services;
using System.IO;
using BusinessIntelligence.MyProvider.Data;
using Genus.IoT.Essentials.Extensions;
using BusinessIntelligence.WorkFlowMapping;
using System;
using WS_NotificationService.Interfaces;
using BusinessIntelligence.Configuration;
using Providers;
using Providers.Utility;

namespace API.Controllers
{
    //[Authorize]
    public class VendorController : BaseAssetMgmtController
    {
        private readonly IVendorService service;
        private readonly ILogger<VendorController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;

        public VendorController(IVendorService vendorService, MasterDataConfiguration masterDataConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<VendorController> logger)
        : base(vendorService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = vendorService;
            this.masterDataConfiguration = masterDataConfiguration;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Vendors")]
        [Route("api/AssetMgmt/Vendors/{companyName}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string companyName, [FromQuery] string workType, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(companyName))
            {
                DataTable dataTable = service.Get(companyName, workType);
                response = base.PackageAsOkResponse(companyName, dataTable);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownload(request, download, format);
            }

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Vendors/Search")]
        public IActionResult SearchVendors([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpPost]
        [Route("api/AssetMgmt/Vendors/New")]
        public IActionResult Add([FromBody] PostRequest<Vendor> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpPost]
        [Route("api/AssetMgmt/Vendors/Update")]
        public IActionResult Update([FromBody] PostRequest<UpdateVendor> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }

        [HttpDelete]
        [Route("api/AssetMgmt/Vendors/{companyName}/{workType}")]
        public IActionResult Delete([FromRoute] string companyName, string workType)
        {
            if (string.IsNullOrEmpty(companyName) || string.IsNullOrEmpty(workType))
            {
                string req = string.IsNullOrEmpty(companyName) ? "companyName" : "workType";
                throw ServiceValidationException.GetInstance(null, new string[] { $"{req} is required" });
            }

            return base.DeleteResource(new Vendor { CompanyName = companyName, WorkType = workType });
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn companyName = dataTable.Columns["CompanyName"];
                companyName.SetOrdinal(0);
                companyName.SetIsLink(true);
                companyName.SetRoute("viewVendor");

                dataTable.Columns["WorkType"].SetOrdinal(1);
                dataTable.Columns["Address"].SetNeedHover(true);
                dataTable.Columns["CreatedDate"].SetFormat("DateTime");

                var vendorType = masterDataConfiguration.GetmasterData("VendorType");

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["WorkType"] = vendorType.GetFindFirstOrDefault(x => x.Key == dr.ReadString("WorkType")).Value;
                }

                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 2;

                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                actions.Add(new Actions { Label = "Delete", ActionName = "Del" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }

        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                var vendorType = masterDataConfiguration.GetmasterData("VendorType");
                int indexer = 1;

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["WorkType"] = vendorType.GetFindFirstOrDefault(x => x.Key == dr.ReadString("WorkType")).Value;
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"Vendor" };
                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["CreatedDate"].DataType = typeof(DateTime);

                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["CompanyName"].ColumnName = "Company Name";
                dataTable.Columns["WorkType"].ColumnName = "Vendor Type";
                dataTable.Columns["ContactPerson"].ColumnName = "Contact Person";
                dataTable.Columns["ContactDetail"].ColumnName = "Contact Number";
                dataTable.Columns["EmailID"].ColumnName = "Email ID";
                dataTable.Columns["Address"].ColumnName = "Address";
                dataTable.Columns["CreatedDate"].ColumnName = "Created Date";

                downloadView.Data = dataTable;
            }

            return downloadView;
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
                    { "createdDateTo", System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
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

            ExtractDateFilters(rangeRequest.Filters);

            return rangeRequest;
        }
    }
}
