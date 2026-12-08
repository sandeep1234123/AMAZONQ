using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using Genus.IoT.Essentials.Extensions;
using BusinessIntelligence.MyProvider.Data;
using System;
using Genus.IoT.Essentials.Services;
using BusinessIntelligence.WorkFlowMapping;
using System.Linq;
using Providers;
using Microsoft.AspNetCore.Authorization;
using System.Globalization;
using WS_NotificationService.Interfaces;
using BusinessIntelligence.Configuration;
using Providers.Utility;

namespace API.Controllers
{
   // [Authorize]
    public class ModemController : BaseAssetMgmtController
    {
        private readonly IModemService service;
        private readonly ILogger<ModemController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;
        public ModemController(IModemService modemService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<ModemController> logger)
            : base(modemService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = modemService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Modem")]
        [Route("api/AssetMgmt/Modem/{modemNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string modemNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(modemNumber))
            {
                DataSet dataset = service.Get(modemNumber);
                View view = BuildDetailView(dataset);
                response = base.PackageAsOkResponse(null, view);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownload(request, download, format);
            }

            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/Modem/New")]
        public IActionResult Add([FromBody] PostRequest<Modem> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpPost]
        [Route("api/AssetMgmt/Modem/Update")]
        public IActionResult Update([FromBody] PostRequest<Modem> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }

        [HttpDelete]
        [Route("api/AssetMgmt/Modem/{modemNumber}")]
        public IActionResult Delete([FromRoute] string modemNumber)
        {
            if (string.IsNullOrEmpty(modemNumber))
            {
                throw ServiceValidationException.GetInstance(null, new string[] { $"{modemNumber} is required" });
            }

            return base.DeleteResource(new Modem { ModemNumber = modemNumber });
        }

        [HttpGet]
        [Route("api/AssetMgmt/Modem/{modemNumber}/StatusHistory")]
        public IActionResult StatusHistory([FromRoute] string modemNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(modemNumber))
            {
                DataTable dataTable = service.GetModemStatusHistory(modemNumber);
                View view = new View { DataGrid = BuildGridViewForMeterStatusHistory(null, dataTable) };
                response = base.PackageAsPartialView(null, view);

                if (download)
                {
                    response = DownloadStatusHistory(modemNumber, response, format);
                }
            }

            return response;
        }
        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn modemNumber = dataTable.Columns["ModemNumber"];
                modemNumber.SetOrdinal(0);
                modemNumber.SetIsLink(true);
                modemNumber.SetRoute("viewModem");

                DataColumn modemtatus = dataTable.Columns["ModemStatus"];
                modemtatus.SetIsLink(true);
                modemtatus.SetRoute("viewModemStatus", true);
                dataTable.Columns["CreatedDate"].SetFormat("DateTime");
                dataTable.Columns["ProjectName"].SetOrdinal(1);

                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 2;

                var Status = masterDataConfiguration.GetmasterData("ServerMeterStatus");
                dataTable.Columns["ModemStatus"].ReadOnly = false;
                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ModemStatus"] = Status?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("ModemStatus")).Value;
                }

                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                actions.Add(new Actions { Label = "Delete", ActionName = "Del" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }

        protected DataGridPartialView BuildGridViewForMeterStatusHistory(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                var Status = masterDataConfiguration.GetmasterData("ServerMeterStatus");
                dataTable.Columns.Add("ScrollNo", typeof(int));
                int totalRows = dataTable.Rows.Count;
                for (int indexer = 0; indexer < totalRows; indexer++)
                {
                    DataRow row = dataTable.Rows[indexer];
                    row["ScrollNo"] = totalRows - indexer;
                    row["Status"] = Status?.GetFindFirstOrDefault(x => x.Key == row.ReadString("Status")).Value;
                    row["Remarks"] = Status?.GetFindFirstOrDefault(x => x.Key == row.ReadString("Remarks")).Value ?? row.ReadString("Remarks");
                }

                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["Date"].SetFormat("DateTime");

                options = options ?? new GridOption();
                options.ServerPagination = false;
                options.ShowPaginationRow = false;
                options.IsShowSrNo = false;

                int? start = null;
                int? end = null;

                if (rangeRequest == null)
                {
                    start = 1;
                    end = 10;
                    rangeRequest = base.BuildRangeRequest(null, start, end, null, null, null);
                }
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options);
        }

        protected ModemView BuildDetailView(DataSet dataSet)
        {
            ModemView view = new ModemView();

            if (dataSet?.Tables.Count > 0)
            {
                var meter = dataSet.Tables[0];

                if (meter.Rows.Count > 0)
                {
                    view.ModemNumber = meter.Rows[0].ReadString("ModemNumber");
                    view.ProjectName = meter.Rows[0].ReadString("ProjectName");
                    view.ManufactureName = meter.Rows[0].ReadString("ManufactureName");
                    view.CommunicationMode = meter.Rows[0].ReadString("CommunicationMode");
                    view.ModemFirmwareVersion = meter.Rows[0].ReadString("ModemFirmwareVersion");
                    view.ModuleFirmwareVersion = meter.Rows[0].ReadString("ModuleFirmwareVersion");
                    view.Sim1 = meter.Rows[0].ReadString("Sim1");
                    view.Sim2 = meter.Rows[0].ReadString("Sim2");
                    view.Seal1 = meter.Rows[0].ReadString("Seal1");
                    view.Seal2 = meter.Rows[0].ReadString("Seal2");
                    view.Seal3 = meter.Rows[0].ReadString("Seal3");
                    view.ProductionYear = meter.Rows[0].ReadInteger("ProductionYear");
                    view.ProductionMonth = meter.Rows[0].ReadInteger("ProductionMonth");
                    view.ModemStatus = meter.Rows[0].ReadString("ModemStatus");
                    view.CreatedDate = meter.Rows[0].ReadDateTime("createddate");
                    view.Createdby = meter.Rows[0].ReadInteger("createdby");
                }

                view.ModemSeals = dataSet.Tables.Count > 1 ? dataSet.Tables[1] : null;
            }

            return view;
        }

        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                int indexer = 1;

                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                }
                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"Modem" };
                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["ModemNumber"].ColumnName = "Modem Number";
                dataTable.Columns["ProjectName"].ColumnName = "Project Name";
                dataTable.Columns["ModemStatus"].ColumnName = "Modem Status";
                dataTable.Columns["ManufactureName"].ColumnName = "Manufacture Name";
                dataTable.Columns["ModemFirmwareVersion"].ColumnName = " Modem Firmware Version";
                dataTable.Columns["ModuleFirmwareVersion"].ColumnName = " Module Firmware Version";
                dataTable.Columns["CommunicationMode"].ColumnName = "Communication Mode";
                dataTable.Columns["Seal1"].ColumnName = "Seal1";
                dataTable.Columns["Seal2"].ColumnName = "Seal2";
                dataTable.Columns["CreatedDate"].ColumnName = "Created Date";
                dataTable.Columns["CreatedBy"].ColumnName = "Created By";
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

        private IActionResult DownloadStatusHistory(string meterNumber, IActionResult response, string format = "xls")
        {
            if (response is OkObjectResult okObjectResult)
            {
                DefaultResponse data = (DefaultResponse)okObjectResult.Value;
                DataTable dt = data?.View?.DataGrid?.RowData;
                DownloadView downloadView = BuildDownloadStatusHistoryView(meterNumber, dt);
                if (format == "xls")
                {
                    response = DownloadExcel(downloadView);
                }
                else
                {
                    response = DownloadPDF(downloadView);
                }
            }

            return response;
        }

        private DownloadView BuildDownloadStatusHistoryView(string meterNumber, DataTable dataTable)
        {
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"Meter" };
                dataTable.Columns.Add("Meter Serial Number", typeof(string));

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["Meter Serial Number"] = meterNumber;
                }

                dataTable.Columns["Meter Serial Number"].SetOrdinal(1);
                dataTable.Columns["Date"].DataType = typeof(DateTime);
                dataTable.Columns["ScrollNo"].ColumnName = "Scroll No";
                dataTable.Columns["Status"].ColumnName = "Status";
                dataTable.Columns["Remarks"].ColumnName = "Remark";
                downloadView.Data = dataTable;
            }

            return downloadView;
        }
    }
}
