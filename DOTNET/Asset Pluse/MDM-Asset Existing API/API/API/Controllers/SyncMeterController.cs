using System.Data;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using BusinessIntelligence.MyProvider.Data;
using Genus.IoT.Essentials.Web.Views;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Genus.IoT.Essentials.Extensions;
using BusinessIntelligence.Interface;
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
    public class SyncMeterController : BaseAssetMgmtController
    {
        private readonly ISyncMeterService service;
        private readonly ILogger<VendorController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;

        public SyncMeterController(ISyncMeterService vendorService, INotificationPublisher notificationPublisher,
            NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration,
            ILogger<VendorController> logger)
       : base(vendorService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = vendorService;
            this.masterDataConfiguration = masterDataConfiguration;
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetSyncMeterDashboard")]
        public IActionResult Dashboard()
        {
            DataSet dataset = service.GetSyncMeterDashboard();
            View view = BuildDashboardView(dataset);
            return base.PackageAsOkResponse(null, view);
        }

        [HttpGet("api/AssetMgmt/DownloadConsumerSyncRemarksDetails")]
        public IActionResult DownloadConsumerSyncRemarksDetails()
        {
            DataTable datatable = service.DownloadConsumerSyncRemarksDetails();
            DownloadView downloadView = base.BuildDownloadView(null, datatable);
            return base.DownloadExcel(downloadView);
        }


        [HttpGet("api/AssetMgmt/DownloadDTSyncRemarksDetails")]
        public IActionResult DownloadDTSyncRemarksDetails()
        {
            DataTable datatable = service.GetDTSyncRemarksDetails();
            DownloadView downloadView = base.BuildDownloadView(null, datatable);
            return base.DownloadExcel(downloadView);
        }


        [HttpGet("api/AssetMgmt/DownloadFeederSyncRemarksDetails")]
        public IActionResult DownloadFeederSyncRemarksDetails()
        {
            DataTable datatable = service.GetFeederSyncRemarksDetails();
            DownloadView downloadView = base.BuildDownloadView(null, datatable);
            return base.DownloadExcel(downloadView);
        }
        public class InitialSyncReport
        {
            public string Zone { get; set; }
            public string Division { get; set; }
            public string Subdivision { get; set; }
            public string ConsumerNumber { get; set; }
            public string MeterNumber { get; set; }
            public string MeterType { get; set; }
            public string InstallationDate { get; set; }
            public string InitialSyncStatus { get; set; }
            public string DaysSinceInstallation { get; set; }
            public string Remarks { get; set; }
        }
        protected SyncMeterView BuildDashboardView(DataSet dataSet)
        {
            SyncMeterView view = new SyncMeterView();

            if (dataSet != null && dataSet.Tables.Count > 0)
            {
                view.SyncDetails = new Dictionary<string, SyncDetails>();

                foreach (DataRow row in dataSet.Tables[0].Rows)
                {
                    string instlType = row["InstlType"].ToString();
                    decimal synced = Convert.ToDecimal(row["Synced"]);
                    decimal notSynced = Convert.ToDecimal(row["NotSynced"]);
                    decimal syncedCount = Convert.ToDecimal(row["SyncedCount"]);
                    decimal notSyncedCount = Convert.ToDecimal(row["NotSyncedCount"]);
                    decimal meterCount = Convert.ToDecimal(row["MeterCount"]);
                    decimal initialSyncReceived = Convert.ToDecimal(row["Initial_sync_received"]);
                    decimal initialSyncPending = Convert.ToDecimal(row["Initial_sync_pending"]);
                    
                        
                    view.SyncDetails[instlType] = new SyncDetails
                    {
                        SyncStatus = new SyncStatus
                        {
                            Synced = synced,
                            NotSynced = notSynced,
                            SyncedCount = syncedCount,
                            NotSyncedCount = notSyncedCount,
                            MeterCount = meterCount,
                            InitialSyncPending = initialSyncPending,
                            InitialSyncReceived = initialSyncReceived
                        },
                        SyncPendingDetails = new List<KeyValuePair<string, decimal>>(),
                        SyncPendingRemarks = new Dictionary<string, decimal>()
                    };
                }

                var distinctInstlTypesInstalled_Date = dataSet.Tables[1].AsEnumerable().Select(row => row["InstlType"].ToString()).Distinct().ToList();

                foreach (var instlType in distinctInstlTypesInstalled_Date)
                {

                    var filteredRows = dataSet.Tables[1].AsEnumerable().Where(row => row["InstlType"].ToString() == instlType);

                    view.SyncDetails[instlType].SyncPendingDetails = filteredRows
                     .GroupBy(row =>
                        {
                            var l2Date = row["l2_date"];
                            return l2Date == DBNull.Value ? "Earlier" : Convert.ToDateTime(l2Date).ToString("dd-MM-yyyy");
                        })
                     .Select(g => new KeyValuePair<string, decimal>(g.Key, g.Sum(row => Convert.ToDecimal(row["Count"]))))
                     .OrderByDescending(kv => kv.Key == "Earlier" ? 1 : 0) // Ensures "Total" is placed last
                     .ToList();
                }


                var distinctInstlTypesSync_Remarks = dataSet.Tables[2].AsEnumerable().Select(row => row["InstlType"].ToString()).Distinct().ToList();

                foreach (var instlType in distinctInstlTypesSync_Remarks)
                {

                    var filteredRows = dataSet.Tables[2].AsEnumerable().Where(row => row["InstlType"].ToString() == instlType);

                    view.SyncDetails[instlType].SyncPendingRemarks = filteredRows.GroupBy(row => row["errmsg"].ToString())
                    .ToDictionary(g => g.Key, g => g.Sum(row => Convert.ToDecimal(row["Count"])));
                }

                var reportList = dataSet.Tables[3].AsEnumerable()
                .Select(row => new InitialSyncReport
                {
                    Zone = row["zone"]?.ToString(),
                    Division = row["division"]?.ToString(),
                    Subdivision = row["subdivision"]?.ToString(),
                    ConsumerNumber = row["consumer_number"]?.ToString(),
                    MeterNumber = row["meter_number"]?.ToString(),
                    MeterType = row["meter_type"]?.ToString(),
                    InstallationDate = row["installation_date"]?.ToString(),
                    InitialSyncStatus = row["initial_sync_status"]?.ToString(),
                    DaysSinceInstallation = row["days_since_installation"]?.ToString(),
                    Remarks = row["remarks"]?.ToString()
                })
                .ToList();

                view.DataGrid = Genus.IoT.Essentials.Web.Views.DataGridPartialView.Build(dataSet.Tables[3]);
                int y = 0;
            }
            
            return view;
        }


    }
}
