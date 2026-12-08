using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class DTInstallationController : BaseAssetMgmtController
    {
        private readonly IDTInstallationService service;
        private readonly ILogger<MeterInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;

        public DTInstallationController(IDTInstallationService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterInstallationController> logger)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/DTMeterInstallation")]
        public IActionResult DTMeterInstallation([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            RangeRequest request = this.BuildRangeRequest(filter);
            return base.GetListDownload(request, download, format);
        }


        [HttpGet]
        [Route("api/AssetMgmt/DTMeterInstallation/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeRequest(filter);
            DataTable dataTable = service.SearchDTInstallated(request);
            return base.PackageAsOkResponse(request, dataTable);
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                DataColumn meterNumber = dataTable.Columns["MeterNumber"];
                meterNumber.SetIsLink(true);
                meterNumber.SetRoute("viewMeterInstallation");
                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 4;
                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                actions.Add(new Actions { Label = "Meter MoveOut", ActionName = "MoveOut" });
                actions.Add(new Actions { Label = "Meter Replacement", ActionName = "Replacement" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }

        protected override DownloadView BuildDownloadView(RangeRequest rangeRequest, DataTable dataTable)
        { 
            DownloadView downloadView = null;

            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns.Add("ScrollNo", typeof(int));
                int indexer = 1;

                dataTable.Columns.Add("Installation Date", typeof(string));
                dataTable.Columns["Installation Date"].SetOrdinal(dataTable.Columns["InstallationDate"].Ordinal);

                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["Installation Date"] = dr.ReadNullableDateTime("InstallationDate")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"DTMeterInstallation" };

                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["SubStationName"].ColumnName = "SubStation Name";
                dataTable.Columns["FeederName"].ColumnName = "Feeder Name";
                dataTable.Columns["DtName"].ColumnName = "Dt Name";
                dataTable.Columns["DTCode"]!.ColumnName = "DT Code";
                dataTable.Columns["DTType"]!.ColumnName = "DT Type";
                dataTable.Columns["DtCapacity"]!.ColumnName = "DT Capacity";
                dataTable.Columns["Latitude"].ColumnName = "Latitude";
                dataTable.Columns["Longitude"].ColumnName = "Longitude";
                dataTable.Columns["MeterNumber"].ColumnName = "Meter NUmber";
                dataTable.Columns["Meter CT"].ColumnName = "Ctratio";
                dataTable.Columns["Meter PT"].ColumnName = "PtRatio";
                dataTable.Columns["External CT"].ColumnName = "External CtRatio";
                dataTable.Columns["External PT"].ColumnName = "External PtRatio";
                dataTable.Columns["MF"].ColumnName = "MF";

                dataTable.Columns.Remove("InstallationDate");

                downloadView.Data = dataTable;
            }

            return downloadView;
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            const string filterKeyCreatedDateFrom = "installationDateFrom";
            const string filterKeyCreatedDateTo = "installationDateTo";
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
                    { "installationDateFrom", System.DateTime.Now.Date.AddDays(-180)},
                     { "installationDateTo", System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                };

                rangeRequest = base.BuildRangeRequest(null, start, end, totalRecords, search, filters);
            }
            else
            {
                rangeRequest = base.BuildRangeRequest(base64JsonString);
                filters = rangeRequest.Filters;

                if (filters is not null)
                {
                    if (filters.ContainsKey(filterKeyCreatedDateFrom))
                    {
                        filters[filterKeyCreatedDateFrom] = GetDateTimeFromJsonFixFormat(filters[filterKeyCreatedDateFrom].ToString());
                    }

                    if (filters.ContainsKey(filterKeyCreatedDateTo))
                    {
                        var filterCreatedDate = Convert.ToDateTime(filters[filterKeyCreatedDateTo]).ToString("yyyy-MM-ddT00:00:00zzz");
                        filterCreatedDate = Convert.ToDateTime(filterCreatedDate).AddDays(1).AddSeconds(-1).ToString("yyyy-MM-ddTHH:mm:sszzz");
                        filters[filterKeyCreatedDateTo] = GetDateTimeFromJsonFixFormat(filterCreatedDate.ToString());
                    }
                }
            }

            if (rangeRequest != null && !rangeRequest.Filters.ContainsKey("InstlType"))
            {
                rangeRequest.Filters.Add("InstlType", "DT Meter");
            }

            return rangeRequest;
        }
    }
}
