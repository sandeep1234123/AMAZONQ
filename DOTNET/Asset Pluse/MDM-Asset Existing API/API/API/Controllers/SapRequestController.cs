using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class SapRequestController : BaseAssetMgmtController
    {
        private readonly ISapRequestService service;
        private readonly ILogger<SapRequestController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;

        public SapRequestController(
            ISapRequestService sapRequestService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration,
            ILogger<SapRequestController> logger)
            : base(sapRequestService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.service = sapRequestService;
            this.logger = logger;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/SapRequest")]
        [Route("api/AssetMgmt/SapRequest/{meterNumber}")]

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
                RangeRequest request = this.BuildRangeRequest1(filter);
                return base.GetListDownload(request, download, format);
          }
              return response;
        }
        [HttpGet]
        [Route("api/AssetMgmt/SapRequest/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpPost]
        [Route("api/AssetMgmt/SapRequest/SendToSap")]
        public IActionResult SendToSap([FromBody] SendToSapRequest request)
        {
            try
            {
                logger.LogInformation("1. SendToSap API called");
                if (request == null)
                {
                    logger.LogWarning("Request is NULL");
                    return BadRequest("Request body is missing.");
                }
                if (request.bpNumbers == null || request.bpNumbers.Count == 0)
                {
                    logger.LogWarning("BP Numbers are empty");
                    return BadRequest("At least one BPNumber is required.");
                }
                logger.LogInformation($"2. BP Numbers Count: {request.bpNumbers.Count}");
                logger.LogInformation($"3. BP Numbers: {string.Join(",", request.bpNumbers)}");

                DataSet ds = service.ProcessAppIds(request.bpNumbers);

                logger.LogInformation("4. ProcessAppIds executed successfully");
                return base.PackageAsOkResponse(null, ds);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "0. Error occurred in SendToSap API");
                return StatusCode(500, "Internal server error. Please check logs.");
            }
        }

        [HttpPost]
        [Route("api/AssetMgmt/SapRequest/Update")]
        public IActionResult Update([FromBody] PostRequest<SapRequest> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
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

        protected SapRequestView BuildDetailView(DataSet dataSet)
        {
            SapRequestView view = new SapRequestView();

            if (dataSet?.Tables.Count > 0)
            {
                var sapRequest = dataSet.Tables[0];

                if (sapRequest.Rows.Count > 0)
                {
                    var row = sapRequest.Rows[0];

                    view.Id = row.ReadInteger("id");
                    view.MessageId = row.ReadString("messageid");
                    view.UtilityCode = row.ReadString("utilitycode");
                    view.RequestType = row.ReadString("requesttype");
                    view.BPNumber = row.ReadString("bpnumber");

                    view.RequestPayload = row.ReadString("requestpayload");
                    view.ResponsePayload = row.ReadString("responsepayload");

                    view.SyncRequired = row["syncrequired"] == DBNull.Value
                        ? (bool?)null
                        : Convert.ToBoolean(row["syncrequired"]);

                    view.SyncAttempts = row.ReadInteger("syncattempts");

                    view.Status = row.ReadString("status");

                    view.SapSuccess = row["sapsuccess"] == DBNull.Value
                        ? (bool?)null
                        : Convert.ToBoolean(row["sapsuccess"]);

                    view.SapErrorCode = row.ReadString("saperrorcode");
                    view.SapErrorMessage = row.ReadString("saperrormessage");

                    view.IsEdited = row["isedited"] == DBNull.Value
                        ? (bool?)null
                        : Convert.ToBoolean(row["isedited"]);

                    view.CreatedBy = row.ReadString("createdby");
                    view.CreatedOn = row.ReadNullableDateTime("createdon");

                    view.ModifiedBy = row.ReadString("modifiedby");   // FIXED
                    view.ModifiedOn = row.ReadNullableDateTime("modifiedon");

                    view.MeterNumber = row.ReadString("mtrno");       // FIXED
                    view.PackageName = row.ReadString("pkgname");     // FIXED
                    view.LastSyncDate = row.ReadNullableDateTime("lastsync_date"); // FIXED
                }
            }

            return view;
        }

        private RangeRequest BuildRangeRequest1(string base64JsonString)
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
        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                if (dataTable.Columns.Contains("mtrno"))
                {
                    dataTable.Columns["mtrno"].ColumnName = "MeterNumber";
                }
                dataTable.Columns["MeterNumber"]?.SetOrdinal(0);

                if (dataTable.Columns.Contains("BPNumber"))
                {
                    dataTable.Columns["BPNumber"].ColumnName = "BPNumber";
                }
                dataTable.Columns["BPNumber"]?.SetOrdinal(1);



                // 2️⃣ Other columns
                dataTable.Columns["RequestType"]?.SetOrdinal(2);
                dataTable.Columns["UtilityCode"]?.SetOrdinal(3);
                dataTable.Columns["Status"]?.SetOrdinal(4);

                // 3️⃣ MessageId at 5th position (index 4)
                DataColumn messageId = dataTable.Columns["MessageId"];
                if (messageId != null)
                {
                    messageId.SetOrdinal(5);
                    messageId.SetIsLink(true);
                    messageId.SetRoute("viewSapRequest");
                }

                dataTable.Columns["SapSuccess"]?.SetOrdinal(6);
                dataTable.Columns["SyncRequired"]?.SetOrdinal(7);
                dataTable.Columns["SyncAttempts"]?.SetOrdinal(8);



                // 🔗 MessageId as clickable link
                //DataColumn messageId = dataTable.Columns["MessageId"];
                //messageId.SetOrdinal(0);
                //messageId.SetIsLink(true);
                //messageId.SetRoute("viewSapRequest"); // React route

                //// 📌 Column ordering
                //dataTable.Columns["mtrno"]?.SetOrdinal(1);
                //dataTable.Columns["UtilityCode"]?.SetOrdinal(2);
                //dataTable.Columns["Status"]?.SetOrdinal(3);
                //dataTable.Columns["SapSuccess"]?.SetOrdinal(4);
                //dataTable.Columns["SyncRequired"]?.SetOrdinal(5);
                //dataTable.Columns["SyncAttempts"]?.SetOrdinal(6);

                // ⏱ Date formatting
                dataTable.Columns["CreatedOn"]?.SetFormat("DateTime");
                dataTable.Columns["LastSync_Date"]?.SetFormat("DateTime");
                dataTable.Columns["ModifiedOn"]?.SetFormat("DateTime");

                // 🧾 JSONB columns → string preview
                if (dataTable.Columns.Contains("RequestPayload"))
                    dataTable.Columns["RequestPayload"].SetFormat("Json");

                if (dataTable.Columns.Contains("ResponsePayload"))
                    dataTable.Columns["ResponsePayload"].SetFormat("Json");

                // ✅ Add display-only columns FIRST
                if (!dataTable.Columns.Contains("SapSuccessText"))
                    dataTable.Columns.Add("SapSuccessText", typeof(string));

                if (!dataTable.Columns.Contains("SyncRequiredText"))
                    dataTable.Columns.Add("SyncRequiredText", typeof(string));

                if (!dataTable.Columns.Contains("IsEditedText"))
                    dataTable.Columns.Add("IsEditedText", typeof(string));


                // 🧠 Boolean readability
                foreach (DataRow dr in dataTable.Rows)
                {
                    bool sapSuccess = dr["SapSuccess"] != DBNull.Value && Convert.ToBoolean(dr["SapSuccess"]);
                    bool syncRequired = dr["SyncRequired"] != DBNull.Value && Convert.ToBoolean(dr["SyncRequired"]);
                    bool isEdited = dr["IsEdited"] != DBNull.Value && Convert.ToBoolean(dr["IsEdited"]);

                    dr["SapSuccessText"] = sapSuccess ? "Success" : "Failed";
                    dr["SyncRequiredText"] = syncRequired ? "Yes" : "No";
                    dr["IsEditedText"] = isEdited ? "Yes" : "No";
                }



                // 🧊 Grid options
                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 1;

                // 🎯 Actions
                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "View", ActionName = "View" });
                actions.Add(new Actions { Label = "Retry Sync", ActionName = "Retry" });
                actions.Add(new Actions { Label = "Edit", ActionName = "Edit" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }
        public class SendToSapRequest
        {
            public List<string> bpNumbers { get; set; }
        }

    }
}
