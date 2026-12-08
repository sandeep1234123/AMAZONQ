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
    // [Authorize]
    public class MeterController : BaseAssetMgmtController
    {
        private readonly IMeterService _meterService;
        private readonly ILogger<MeterController> _logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;
        private readonly ImdmMtrngModeService imdmMtrngModeService;
        public MeterController(IMeterService meterService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterController> logger, ImdmMtrngModeService imdmMtrngModeService)
            : base(meterService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this._logger = logger;
            this._meterService = meterService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
            this.imdmMtrngModeService = imdmMtrngModeService;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Meter")]
        [Route("api/AssetMgmt/Meter/{meterNumber}")]
        public IActionResult List([FromQuery] string filter, [FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataSet dataset = _meterService.Get(meterNumber);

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


      
        [HttpGet]
        [Route("api/AssetMgmt/Meter/Search")]
        public IActionResult Search([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);

            DataTable dataTable = _meterService.Search(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/ProjectType")]
        public IActionResult Project([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);

            DataTable dataTable = _meterService.ProjectName(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Meter/{meterNumber}/StatusHistory")]
        public IActionResult StatusHistory([FromRoute] string meterNumber, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(meterNumber))
            {
                DataTable dataTable = _meterService.GetMeterStatusHistory(meterNumber);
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
        [Route("api/AssetMgmt/Meter/New")]
        public IActionResult Add([FromBody] PostRequest<Meter> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.AddResource(request.Entity);
        }

        /// <summary>
        /// batch meter status change reuse of ok meter
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        //[BasicAuth]
        [HttpPost("api/AssetMgmt/meter/status")]
        public async Task<IActionResult> ProcessMeterStatusBatch([FromBody] List<MeterStatusDto> request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                ApiResponses result = await _meterService.ProcessMeterStatusBatchAsync(request);

                if (!result.Success)
                    return BadRequest(result.Message);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in api/AssetMgmt/meter/status");

                return StatusCode(StatusCodes.Status500InternalServerError,
                    new
                    {
                        Success = false,
                        Message = ex.Message
                    });
            }
        }

        [HttpPost]
        [Route("api/AssetMgmt/Meter/Update")]
        public IActionResult Update([FromBody] PostRequest<Meter> request)
        {
            if (request is null || request.Entity is null)
            {
                string req = request is null ? "request" : "request.Entity";
                throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {req}");
            }

            return base.UpdateResource(request.Entity);
        }

        [HttpDelete]
        [Route("api/AssetMgmt/Meter/{meterNumber}")]
        public IActionResult Delete([FromRoute] string meterNumber)
        {
            if (string.IsNullOrEmpty(meterNumber))
            {
                throw ServiceValidationException.GetInstance(null, new string[] { "MeterNumber is required" });
            }

            return base.DeleteResource(new Meter { MeterNumber = meterNumber });
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {

            if (dataTable.Columns.Count > 1)
            {
                DataColumn meterNumber = dataTable.Columns["MeterNumber"];
                meterNumber.SetOrdinal(0);
                meterNumber.SetIsLink(true);
                meterNumber.SetRoute("viewMeter");

                DataColumn meterStatus = dataTable.Columns["MeterStatus"];
                meterStatus.SetIsLink(true);
                meterStatus.SetRoute("viewMeterStatus", true);
                dataTable.Columns["CreatedDate"].SetFormat("DateTime");
                dataTable.Columns["DispatchDate"].SetFormat("Date");
                dataTable.Columns["DeliveryChallanDate"].SetFormat("Date");
                dataTable.Columns["ReceivedDate"].SetFormat("Date");
                dataTable.Columns["ProjectName"].SetOrdinal(1);

                options = options ?? new GridOption();
                options.NoOfColumnToFreeze = 2;

                dataTable.Columns.Add("CurrentRating", typeof(string));
                dataTable.Columns.Add("ProductionDate", typeof(string));

                var meterPhase = masterDataConfiguration.GetmasterData("MeterPhase");
                var meterWire = masterDataConfiguration.GetmasterData("MeterWire");
                var meterClass = masterDataConfiguration.GetmasterData("MeterClass");
                var meterPaymentMode = masterDataConfiguration.GetmasterData("MeterPaymentMode");
                var meterMeteringMode = masterDataConfiguration.GetmasterData("MeterMeteringMode");
                var meterCTType = masterDataConfiguration.GetmasterData("MeterCTType");
                var meterVoltageRating = masterDataConfiguration.GetmasterData("MeterVoltageRating");
                var meterCommunicationMode = masterDataConfiguration.GetmasterData("MeterCommunicationMode");
                var meterCTRatio = masterDataConfiguration.GetmasterData("MeterCTRatio");
                var meterConstant = masterDataConfiguration.GetmasterData("MeterConstant");
                var meterRating = masterDataConfiguration.GetmasterData("MeterRating");
                var Status = masterDataConfiguration.GetmasterData("ServerMeterStatus");
                // var meterModeMap = imdmMtrngModeService.GetMeteringModeMap(dataTable);
                foreach (DataColumn col in dataTable.Columns)
                {
                    col.ReadOnly = false;
                }
                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["Phase"] = meterPhase?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Phase")).Value;
                    dr["Wire"] = meterWire?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Wire")).Value;
                    dr["Class"] = meterClass?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("Class")).Value;
                    dr["PaymentMode"] = meterPaymentMode?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("PaymentMode")).Value;
                    dr["MeteringMode"] = meterMeteringMode?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("MeteringMode")).Value;
                    // dr["MeteringMode"] = dr.ReadString("MeteringMode");
                    // var meterNo = dr.ReadString("MeterNumber");
                    //  dr["MeteringMode"] =!string.IsNullOrWhiteSpace(meterNo)&& meterModeMap.TryGetValue(meterNo, out var mode)&& !string.IsNullOrWhiteSpace(mode) ? mode : string.Empty;
                    dr["CTWC"] = meterCTType?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("CTWC")).Value;
                    dr["VoltageRating"] = meterVoltageRating?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("VoltageRating")).Value;
                    dr["CommunicationMode"] = meterCommunicationMode?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("CommunicationMode")).Value;
                    dr["MeterConstant"] = meterConstant?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("MeterConstant")).Value;
                    dr["CurrentRating"] = meterRating?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("CurrentRating")).Value;
                    dr["MeterStatus"] = Status?.GetFindFirstOrDefault(x => x.Key == dr.ReadString("MeterStatus")).Value;
                    dr["CurrentRating"] = $"{dr.ReadString("CurrentRatingMin")}-{dr.ReadString("CurrentRatingMax")} A";
                    dr["ProductionDate"] = $"{dr["ProductionMonth"]: 00}/{dr["ProductionYear"]}";
                }
                dataTable.Columns["ProductionDate"].SetOrdinal(dataTable.Columns["ProductionYear"].Ordinal);
                dataTable.Columns["CurrentRating"].SetOrdinal(dataTable.Columns["CurrentRatingMin"].Ordinal);
                dataTable.Columns.Remove("CurrentRatingMin");
                dataTable.Columns.Remove("CurrentRatingMax");
                dataTable.Columns.Remove("ProductionMonth");
                dataTable.Columns.Remove("ProductionYear");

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
                dataTable.Columns["Status"].ReadOnly = false;
                dataTable.Columns["Remarks"].ReadOnly = false;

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

        protected MeterView BuildDetailView(DataSet dataSet)
        {
            MeterView view = new MeterView();
            var meterModeMap = imdmMtrngModeService.GetMeteringModeMap(dataSet.Tables[0]);

            if (dataSet?.Tables.Count > 0)
            {
                var meter = dataSet.Tables[0];
                if (meter.Rows.Count > 0)
                {
                    view.MeterNumber = meter.Rows[0].ReadString("MeterNumber");
                    view.ProjectName = meter.Rows[0].ReadString("ProjectName");
                    view.ManufactureName = meter.Rows[0].ReadString("ManufactureName");
                    view.CommunicationMode = meter.Rows[0].ReadString("CommunicationMode");
                    view.Phase = meter.Rows[0].ReadString("Phase");
                    view.Wire = meter.Rows[0].ReadString("Wire");
                    view.Class = meter.Rows[0].ReadString("Class");
                    view.MeterConstant = meter.Rows[0].ReadString("MeterConstant");
                    view.CurrentRatingMin = meter.Rows[0].ReadString("CurrentRatingMin");
                    view.CurrentRatingMax = meter.Rows[0].ReadString("CurrentRatingMax");
                    view.VoltageRating = meter.Rows[0].ReadString("VoltageRating");
                    //view.MeteringMode = meter.Rows[0].ReadString("MeteringMode");
                    var meterNo = meter.Rows[0].ReadString("MeterNumber");
                    view.MeteringMode = !string.IsNullOrWhiteSpace(meterNo) && meterModeMap.TryGetValue(meterNo, out var mode) && !string.IsNullOrWhiteSpace(mode) ? mode : string.Empty; ;
                    view.CTWC = meter.Rows[0].ReadString("CTWC");
                    view.CtRatio = meter.Rows[0].ReadString("CtRatio");
                    view.PtRatio = meter.Rows[0].ReadString("PtRatio");
                    view.FirmwareVersion = meter.Rows[0].ReadString("FirmwareVersion");
                    view.NicFwVersion = meter.Rows[0].ReadString("NicFwVersion");
                    view.NicHwVersion = meter.Rows[0].ReadString("NicHwVersion");
                    view.SimId = meter.Rows[0].ReadString("SimId");
                    view.MeterIPAddress = meter.Rows[0].ReadString("MeterIPAddress");
                    view.DigitalDigit = meter.Rows[0].ReadInteger("DigitalDigit");
                    view.DispatchDate = meter.Rows[0].ReadNullableDateTime("DispatchDate");
                    view.DeliveryChallanDate = meter.Rows[0].ReadNullableDateTime("DeliveryChallanDate");
                    view.ReceivedDate = meter.Rows[0].ReadNullableDateTime("ReceivedDate");
                    view.NicSerialNumber = meter.Rows[0].ReadString("NicSerialNumber");
                    view.MultiplicationFactor = meter.Rows[0].ReadString("MultiplicationFactor");
                    view.PaymentMode = meter.Rows[0].ReadString("PaymentMode");
                    view.ProductionYear = meter.Rows[0].ReadInteger("ProductionYear");
                    view.ProductionMonth = meter.Rows[0].ReadInteger("ProductionMonth");
                    view.MeterStatus = meter.Rows[0].ReadString("MeterStatus");
                }
                if (dataSet.Tables.Count > 2)
                {
                    var meterFile = dataSet.Tables[2];
                    if (meterFile.Rows.Count > 0)
                    {
                        view.DeliveryChallanNumber = meterFile.Rows[0].ReadString("DeliveryChallanNumber");
                        view.DispatchInstructionNumber = meterFile.Rows[0].ReadString("DispatchInstructionNumber");
                        view.InspectionReport = meterFile.Rows[0].ReadString("InspectionReport");
                        view.DeliveryChallanFile = meterFile.Rows[0].ReadString("DeliveryChallanFile");
                        view.DispatchInstructionFile = meterFile.Rows[0].ReadString("DispatchInstructionFile");
                        view.InspectionReportFile = meterFile.Rows[0].ReadString("InspectionReportFile");
                    }
                }
                view.MeterSeals = dataSet.Tables.Count > 1 ? dataSet.Tables[1] : null;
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
