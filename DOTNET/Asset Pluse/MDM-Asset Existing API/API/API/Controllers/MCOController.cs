using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers;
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
   // [Authorize]
    public class MCOController : BaseAssetMgmtController
    {
        private readonly IMCOService service;
        private readonly ILogger<MCOController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;
        public MCOController(IMCOService mcoService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MCOController> logger)
            : base(mcoService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = mcoService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/MCO")]
        [Route("api/AssetMgmt/MCO/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet dataset = service.Get(meterNumber);
                InitialMaster view = BuildDetailView(dataset);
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
        [Route("api/AssetMgmt/MCOErrorFileSM")]
        [Route("api/AssetMgmt/MCOErrorFileSM/{meterNumber}")]
        public IActionResult ListErrorFileSM([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet dataset = service.GetErrorFile(meterNumber);
                InitialMasterSM view = BuildDetailViewSM(dataset);
                response = base.PackageAsOkResponse(null, view);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetErrorListDownloadSM(request, download, format);
            }

            return response;
        }


        [HttpGet]
        [Route("api/AssetMgmt/MCOErrorFile")]
        [Route("api/AssetMgmt/MCOErrorFile/{meterNumber}")]
        public IActionResult ListErrorFile([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet dataset = service.Get(meterNumber);
                InitialMaster view = BuildDetailView(dataset);
                response = base.PackageAsOkResponse(null, view);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetErrorListDownload(request, download, format);
            }

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/MCOCorrectExcel")]
        public async Task<IActionResult> ExportInitialMasterLast24Hours()
        {
            var result = await service.ExportInitialMasterLast24HoursAsync();
            return Ok(result);
        }
        [HttpGet]
        [Route("api/AssetMgmt/MCOCorrectExcelSM")]
        public async Task<IActionResult> ExportInitialMasterSMLast24Hours()
        {
            var result = await service.ExportInitialMasterSMLast24HoursAsync();
            return Ok(result);
        }
        #region exel 
        [HttpGet]
        [Route("api/AssetMgmt/MCOExcel")]
        public async Task<IActionResult> ImportExcel()
        {
            await service.ImportLatestExcelAsync();
            return Ok("Excel data inserted successfully.");
        }
        #endregion
        #region exel 
        [HttpGet]
        [Route("api/AssetMgmt/MCOExcelSM")]
        public async Task<IActionResult> ImportExcelSM()
        {
            await service.ImportLatestExcelAsyncSM();
            return Ok("Excel data inserted successfully.");
        }
        #endregion

        [HttpGet]
        [Route("api/AssetMgmt/MCOSM")]
        [Route("api/AssetMgmt/MCOSM/{meterNumber}")]
        public IActionResult ListSm([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet dataset = service.Get(meterNumber);
                InitialMasterSM view = BuildDetailViewSM(dataset);
                response = base.PackageAsOkResponse(null, view);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                response = base.GetListDownloadSm(request, download, format);
            }

            return response;
        }
        
        
        [HttpGet]
        [Route("api/AssetMgmt/MCO/GetCounts")]
        public IActionResult GetMCOCounts()
        {
            try
            {
                return Ok(service.GetMCOCounts());
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }


        [HttpGet]
        [Route("api/AssetMgmt/MCO/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);

            return base.PackageAsOkResponse(request, dataTable);
        }
        [HttpGet]
        [Route("api/AssetMgmt/MCO/SearchSM")]
        public IActionResult SearchSM([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.SearchSM(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MCO/{meterNumber}/StatusHistory")]
        public IActionResult StatusHistory([FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataTable dataTable = service.GetMeterStatusHistory(meterNumber);
                View view = new View { DataGrid = BuildGridViewForMeterStatusHistory(null, dataTable) };
                response = base.PackageAsPartialView(null, view);

                if (download)
                {
                    response = DownloadStatusHistory(meterNumber, response, format);
                }
            }

            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/MCO/New")]
        public IActionResult Add([FromBody] PostRequest<Meter> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        [HttpPost]
        [Route("api/AssetMgmt/MCO/Update")]
        public IActionResult Update([FromBody] PostRequest<InitialMaster> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }

        [HttpPost]
        [Route("api/AssetMgmt/MCO/UpdateSM")]
        public IActionResult UpdateSM([FromBody] PostRequest<InitialMasterSM> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResourceSM(request.Entity);
        }
        [HttpPost("api/AssetMgmt/MCO/UpdatePending")]
       
        public IActionResult BulkUpdateSyncStatus([FromBody] List<string> accountIds)
        {
            if (accountIds == null || accountIds.Count == 0)
                return BadRequest("AccountId list cannot be empty.");

            bool result = service.BulkUpdateSyncStatus(accountIds);

            return Ok(new
            {
                Message = "Sync status updated successfully",
                RecordsProcessed = accountIds.Count,
                Success = result
            });
        }


        [HttpPost("api/AssetMgmt/MCO/UpdatePendingSM")]

        public IActionResult BulkUpdateSyncStatusSM([FromBody] List<string> accountIds)
        {
            if (accountIds == null || accountIds.Count == 0)
                return BadRequest("AccountId list cannot be empty.");

            bool result = service.BulkUpdateSyncStatusSM(accountIds);

            return Ok(new
            {
                Message = "Sync status updated successfully",
                RecordsProcessed = accountIds.Count,
                Success = result
            });
        }





        [HttpDelete]
        [Route("api/AssetMgmt/MCO/{meterNumber}")]
        public IActionResult Delete([FromRoute] string meterNumber)
        {
            if (string.IsNullOrEmpty(meterNumber))
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "MeterNumber is required" });
            }

            return base.DeleteResource(new Meter { MeterNumber = meterNumber});
        }


        protected override DataGridPartialView BuildGridPartialView(
    RangeRequest rangeRequest,
    DataTable dataTable,
    GridOption options = null,
    List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                // AccountId (previously MeterNumber)
                DataColumn accountId = dataTable.Columns["AccountId"];
                accountId.SetOrdinal(0);
                accountId.SetIsLink(true);
                accountId.SetRoute("viewMCO");

                // Date formatting
                dataTable.Columns["CreatedDate"].SetFormat("DateTime");
                dataTable.Columns["meterreplacementdate"].SetFormat("Date");

                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 1;

                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Update", ActionName = "Edit" });
                //actions.Add(new Actions { Label = "Delete", ActionName = "Del" });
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

        protected InitialMaster BuildDetailView(DataSet dataSet)
        {
            InitialMaster view = new InitialMaster();

            if (dataSet?.Tables.Count > 0)
            {
                var mco = dataSet.Tables[0];

                if (mco.Rows.Count > 0)
                {
                    view.AccountID = mco.Rows[0].ReadString("AccountId");
                    view.NETMetering = mco.Rows[0].ReadString("NetMetering");
                    view.RatingOfMeter = mco.Rows[0].ReadString("RatingOfMeter");
                    view.MeterReplacementDate = mco.Rows[0].ReadNullableDateTime("MeterReplacementDate");

                    view.FinalReadKW = mco.Rows[0].ReadLong("FinalReadKW");
                    view.FinalReadKVA = mco.Rows[0].ReadLong("FinalReadKVA");

                    view.MeterBodySealNumber01 = mco.Rows[0].ReadString("MeterBodySealNumber01");
                    view.MeterBoxSealNumber01 = mco.Rows[0].ReadString("MeterBoxSealNumber01");
                    view.MeterChamberSealNumber = mco.Rows[0].ReadString("MeterChamberSealNumber");
                    view.MeterManufacturerSealNumber = mco.Rows[0].ReadString("MeterManufacturerSealNumber");

                    view.NICSealNo = mco.Rows[0].ReadString("NicSealNo");
                    view.MeterTPSealNo = mco.Rows[0].ReadString("MeterTpSealNo");

                    view.MeterBodySealNumber02 = mco.Rows[0].ReadString("MeterBodySealNumber02");
                    view.MeterBoxSealNumber02 = mco.Rows[0].ReadString("MeterBoxSealNumber02");
                    view.CreatedDate = mco.Rows[0].ReadNullableDateTime("CreatedDate");
                }
            }

            return view;
        }
        protected InitialMasterSM BuildDetailViewSM(DataSet dataSet)
        {
            InitialMasterSM view = new InitialMasterSM();

            if (dataSet?.Tables.Count > 0)
            {
                var mco = dataSet.Tables[0];

                if (mco.Rows.Count > 0)
                {
                    view.AccountId = mco.Rows[0].ReadString("AccountId");
                    view.NetMetering = mco.Rows[0].ReadString("NetMetering");
                    view.RatingOfMeter = mco.Rows[0].ReadString("RatingOfMeter");
                    view.MeterReplacementDate = (DateTime)mco.Rows[0].ReadNullableDateTime("MeterReplacementDate");

                    view.FinalReadKw = mco.Rows[0].ReadLong("FinalReadKW");
                    view.FinalReadKva = mco.Rows[0].ReadLong("FinalReadKVA");

                    view.MeterBodySealNumber = mco.Rows[0].ReadString("MeterBodySealNumber");
                    view.MeterBoxSealNumber = mco.Rows[0].ReadString("MeterBoxSealNumber");
                    view.MeterChamberSealNumber = mco.Rows[0].ReadString("MeterChamberSealNumber");
                    view.MeterManufacturerSealNumber = mco.Rows[0].ReadString("MeterManufacturerSealNumber");

                    view.NicSealNo = mco.Rows[0].ReadString("NicSealNo");
                    view.MeterTpSealNo = mco.Rows[0].ReadString("MeterTpSealNo");

                    view.MeterBodySealNumber02 = mco.Rows[0].ReadString("MeterBodySealNumber02");
                    view.MeterBoxSealNumber02 = mco.Rows[0].ReadString("MeterBoxSealNumber02");
                    view.CreatedDate = mco.Rows[0].ReadNullableDateTime("CreatedDate");
                }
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

                var meterPhase = masterDataConfiguration.GetmasterData("MeterPhase");
                var meterWire = masterDataConfiguration.GetmasterData("MeterWire");
                var meterClass = masterDataConfiguration.GetmasterData("MeterClass");
                var meterPaymentMode = masterDataConfiguration.GetmasterData("MeterPaymentMode");
                var meterMeteringMode = masterDataConfiguration.GetmasterData("MeterMeteringMode");
                var meterCTType = masterDataConfiguration.GetmasterData("MeterCTType");
                var meterVoltageRating = masterDataConfiguration.GetmasterData("MeterVoltageRating");
                var meterCommunicationMode = masterDataConfiguration.GetmasterData("MeterCommunicationMode");
                var meterConstant = masterDataConfiguration.GetmasterData("MeterConstant");
                var meterRating = masterDataConfiguration.GetmasterData("MeterRating");
                var Status = masterDataConfiguration.GetmasterData("ServerMeterStatus");

                dataTable.Columns["DeliveryChallanDate"].ColumnName = "DeliveryChallanDateDB";
                dataTable.Columns["DispatchDate"].ColumnName = "DispatchDateDB";
                dataTable.Columns["ReceivedDate"].ColumnName = "ReceivedDateDB";

                dataTable.Columns.Add("DeliveryChallanDate", typeof(string));
                dataTable.Columns.Add("DispatchDate", typeof(string));
                dataTable.Columns.Add("ReceivedDate", typeof(string));

                dataTable.Columns["DeliveryChallanDate"].SetOrdinal(dataTable.Columns["DeliveryChallanDateDB"].Ordinal);
                dataTable.Columns["DispatchDate"].SetOrdinal(dataTable.Columns["DispatchDateDB"].Ordinal);
                dataTable.Columns["ReceivedDate"].SetOrdinal(dataTable.Columns["ReceivedDateDB"].Ordinal);

                string shortDatePattern = user?.Configuration?.OrgConfig?.CultureInfo?.DateTimeFormats?.ShortDatePattern ?? "dd/MM/yyyy";

                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["ScrollNo"] = indexer++;
                    dr["Phase"] = meterPhase.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Phase")).Value;
                    dr["Wire"] = meterWire.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Wire")).Value;
                    dr["Class"] = meterClass.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Class")).Value;
                    dr["PaymentMode"] = meterPaymentMode.GetFindFirstOrDefault(x => x.Key == dr.ReadString("PaymentMode")).Value;
                    dr["MeteringMode"] = meterMeteringMode.GetFindFirstOrDefault(x => x.Key == dr.ReadString("MeteringMode")).Value;
                    dr["CTWC"] = meterCTType.GetFindFirstOrDefault(x => x.Key == dr.ReadString("CTWC")).Value;
                    dr["VoltageRating"] = meterVoltageRating.GetFindFirstOrDefault(x => x.Key == dr.ReadString("VoltageRating")).Value;
                    dr["CommunicationMode"] = meterCommunicationMode.GetFindFirstOrDefault(x => x.Key == dr.ReadString("CommunicationMode")).Value;
                    dr["MeterConstant"] = meterConstant.GetFindFirstOrDefault(x => x.Key == dr.ReadString("MeterConstant")).Value;
                    dr["CurrentRating"] = meterRating.GetFindFirstOrDefault(x => x.Key == dr.ReadString("CurrentRating")).Value;
                    dr["MeterStatus"] = Status.GetFindFirstOrDefault(x => x.Key == dr.ReadString("MeterStatus")).Value;

                    dr["DeliveryChallanDate"] = dr.ReadNullableDateTime("DeliveryChallanDateDB")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                    dr["DispatchDate"] = dr.ReadNullableDateTime("DispatchDateDB")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                    dr["ReceivedDate"] = dr.ReadNullableDateTime("ReceivedDateDB")?.ToString(shortDatePattern, CultureInfo.InvariantCulture);
                }

                downloadView = new DownloadView { Title = !string.IsNullOrEmpty(dataTable.TableName) ? dataTable.TableName : $"Meter" };
                dataTable.Columns["ScrollNo"].SetOrdinal(0);
                dataTable.Columns["CreatedDate"].DataType = typeof(DateTime);
                //dataTable.Columns["DeliveryChallanDate"].DataType = typeof(DateTime);
                //dataTable.Columns["DispatchDate"].DataType = typeof(DateTime);
                //dataTable.Columns["ReceivedDate"].DataType = typeof(DateTime);
                dataTable.Columns["ScrollNo"].ColumnName = "S.No.";
                dataTable.Columns["MeterNumber"].ColumnName = "Meter Number";
                dataTable.Columns["ProjectName"].ColumnName = "Project Name";
                dataTable.Columns["ReceivedDate"].ColumnName = "Received Date";
                dataTable.Columns["MeterStatus"].ColumnName = "Meter Status";
                dataTable.Columns["ManufactureName"].ColumnName = "Manufacture Name";
                dataTable.Columns["MeteringMode"].ColumnName = "Metering Mode";
                dataTable.Columns["PaymentMode"].ColumnName = "Payment Mode";
                dataTable.Columns["Phase"].ColumnName = "Phase";
                dataTable.Columns["CTWC"].ColumnName = "CT/WC";
                dataTable.Columns["CTRatio"].ColumnName = "CT Ratio";
                dataTable.Columns["PTRatio"].ColumnName = "PT Ratio";
                dataTable.Columns["ProductionDate"].ColumnName = "Production Date";
                dataTable.Columns["Wire"].ColumnName = "Wire";
                dataTable.Columns["Class"].ColumnName = "Class";
                dataTable.Columns["MeterConstant"].ColumnName = "MeterConstant";
                dataTable.Columns["CurrentRating"].ColumnName = "CurrentRating";
                dataTable.Columns["VoltageRating"].ColumnName = "VoltageRating(V)";
                dataTable.Columns["DigitalDigit"].ColumnName = "Digital Digit";
                dataTable.Columns["MultiplicationFactor"].ColumnName = "Multiplication Factor";
                dataTable.Columns["FirmwareVersion"].ColumnName = "Firmware Version";
                dataTable.Columns["CommunicationMode"].ColumnName = "Communication Mode";
                dataTable.Columns["NicSerialNumber"].ColumnName = "Nic Serial Number";
                dataTable.Columns["NicHwVersion"].ColumnName = "Nic Hw Version";
                dataTable.Columns["NicFwVersion"].ColumnName = "Nic Fw Version";
                dataTable.Columns["SimId"].ColumnName = "Sim Id";
                dataTable.Columns["MeterIPAddress"].ColumnName = "Meter IP Address";
                dataTable.Columns["DeliveryChallanDate"].ColumnName = "Delivery Challan Date";
                dataTable.Columns["DispatchDate"].ColumnName = "Dispatch Date";
                dataTable.Columns["CreatedDate"].ColumnName = "Created Date";

                dataTable.Columns.Remove("DeliveryChallanDateDB");
                dataTable.Columns.Remove("DispatchDateDB"); 
                dataTable.Columns.Remove("ReceivedDateDB");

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
