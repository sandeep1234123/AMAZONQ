using API.CustomeFilter;
using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers;
using Providers.Common.Data;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{

    public class McoResyncController : BaseAssetMgmtController
    {
        private readonly IMCOService service;
        private readonly ILogger<MCOController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;
        public McoResyncController(IMCOService mcoService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MCOController> logger)
            : base(mcoService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = mcoService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
        }


        //[HttpGet]
        //[Route("api/AssetMgmt/McoResync")]
        //[Route("api/AssetMgmt/McoResync/{meterNumber}")]

        ////public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        //{
        //    IActionResult response = null;
        //    if (!string.IsNullOrEmpty(meterNumber))
        //    {
        //        DataSet dataset = service.Get(meterNumber);

        //        View view = BuildDetailView(dataset);
        //        response = base.PackageAsOkResponse(null, view);
        //    }
        //    else
        //    {
        //        RangeRequest request = this.BuildRangeRequest(filter);
        //        response = base.GetMCOListDownload(request, download, format);
        //    }
        //    return response;
        //}
        [HttpGet]
        [Route("api/AssetMgmt/MCOResyncList")]
        [Route("api/AssetMgmt/MCOResyncList/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet dataset = service.Get(meterNumber);

                View view = BuildDetailView(dataset);   
                response = base.PackageAsOkResponse(null, view);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetMCOListDownload(request, download, format);
            }
            return response;
        }


        [HttpGet]
        [Route("api/AssetMgmt/McoResync/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);

            DataTable dataTable = service.SearchMCOResync(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpPost]
        [Route("api/AssetMgmt/McoResync/Resync")]
        public IActionResult Update([FromBody] MCOResyncRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.meterNumber))
            {
                return BadRequest("Meter Number is required.");
            }

            bool updated = service.UpdateMCOResync(request.meterNumber);

            return Ok(new
            {
                Status = updated ? "Success" : "Failed"
            });
        }
        private RangeRequest BuildRangeSearchRequest(string base64JsonString)
        {
            RangeRequest rangeRequest = null;

            rangeRequest = base.BuildRangeRequest(base64JsonString);
            rangeRequest.Start = 1;
            rangeRequest.End = 20;

            ExtractDateFilters(rangeRequest.Filters);

            if (rangeRequest.Filters is not null)
            {
                if (rangeRequest.Filters.TryGetValue("type", out var value))
                {
                    rangeRequest.Filters.Add(Convert.ToString(value), masterInstallationWorkFlow.GetApplicableStatuses(Convert.ToString(value)));
                }
            }

            return rangeRequest;
        }
        protected MCOResync BuildDetailView(DataSet dataSet)
        {
            MCOResync view = new MCOResync();

            if (dataSet?.Tables.Count > 0)
            {
                var mcoResync = dataSet.Tables[0];

                if (mcoResync.Rows.Count > 0)
                {
                    var row = mcoResync.Rows[0];

                    view.ConsumerNumber = row.ReadString("ConsumerNumber");
                    view.MeterNumber = row.ReadString("MeterNumber");
                    view.LastSyncDate = row.ReadNullableDateTime("LastSyncDate");
                    view.SyncStatus = row.ReadString("SyncStatus");
                    view.SyncRemarks = row.ReadString("SyncRemarks");
                }
            }
            return view;
        }
        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null,List<Actions> actions = null)
        {
            if (dataTable != null && dataTable.Columns.Count > 0)
            {
                if (dataTable.Columns.Contains("MeterNumber"))
                {
                    DataColumn meterNumber = dataTable.Columns["MeterNumber"];
                    meterNumber.SetOrdinal(0);

                }
                if (dataTable.Columns.Contains("LastAttemptSyncDatetime"))
                {
                    dataTable.Columns["LastAttemptSyncDatetime"]
                        .SetFormat("DateTime");
                }

                options ??= new GridOption();

                options.NoOfColumnToFreeze = 1;

                foreach (DataColumn col in dataTable.Columns)
                {
                    col.ReadOnly = false;
                }

                actions ??= new List<Actions>();

                // Add only if required
                 actions.Add(new Actions { Label = "Resync", ActionName = "Resync" });
            }
            return base.BuildGridPartialView(
                rangeRequest,
                dataTable,
                options,
                actions);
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
                    { "createdDateFrom", System.DateTime.Now.Date.AddDays(-180)},
                    { "createdDateTo", System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)}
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

    }
}
