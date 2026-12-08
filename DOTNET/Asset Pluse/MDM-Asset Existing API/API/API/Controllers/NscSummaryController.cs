using API.CustomeFilter;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.Mapper;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using DocumentFormat.OpenXml.Math;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using iText.Kernel.Pdf;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public partial class NscSummaryController : BaseAssetMgmtController
    {
        private readonly IMeterInstallationService service;
        private readonly ILogger<MeterInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        private readonly IMeterInstallationMapper _mapper;
        private readonly AutoMapper.Configuration.IConfiguration _configuration;   

        public NscSummaryController(IMeterInstallationService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, IMeterInstallationMapper meterInstallationMapper, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterInstallationController> logger)
       : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
            this._mapper = meterInstallationMapper;
        }

        #region NSC Workflow



        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/GetNSCReport")]
        public IActionResult GetNSCReport(
    [FromQuery] DateTime fromDate,
    [FromQuery] DateTime toDate,
    [FromQuery] string zone,
    [FromQuery] string circle,
    [FromQuery] string division,
    [FromQuery] string subdivision,
    [FromQuery] int pageStart = 1,
    [FromQuery] int pageEnd = 50,
    [FromQuery] bool download = false,
    [FromQuery] string format = "xlsx")
        {
            try
            {
                // 1. If download is requested, run the download directly using the repo pipeline
                if (download)
                {
                    // For a full file download, bypass pagination limits by passing 1 to max value 
                    var allRecords = service.GetNSCDashboardDetailsAsync(
                        fromDate,
                        toDate,
                        zone,
                        circle,
                        division,
                        subdivision,
                        1,
                        1000000); // High upper limit to fetch all records for export

                    if (allRecords == null || !allRecords.Any())
                    {
                        return PackageAsBadResponse(
                            "GetNSCReport",
                            OperationStatus.ValidationFailure,
                            new[] { "No Record Found to download" });
                    }

                    MemoryStream fileStream;
                    string contentType;
                    string fileName;

                    // Route to specific stream generator based on format parameter (timestamps removed from fileName)
                    if (format.Equals("csv", StringComparison.OrdinalIgnoreCase))
                    {
                        fileStream = ExportToCsvStream(allRecords);
                        contentType = "text/csv";
                        fileName = "NSC_Report.csv";
                    }
                    else // Defaults to xlsx
                    {
                        fileStream = ExportToXlsxStream(allRecords);
                        contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                        fileName = "NSC_Report.xlsx";
                    }

                    return File(fileStream, contentType, fileName);
                }

                // 2. Otherwise, treat it as a standard paginated grid lookup
                var result = service.GetNSCDashboardDetailsAsync(
                    fromDate,
                    toDate,
                    zone,
                    circle,
                    division,
                    subdivision,
                    pageStart,
                    pageEnd);

                if (result == null || !result.Any())
                {
                    return PackageAsBadResponse(
                        "GetNSCReport",
                        OperationStatus.ValidationFailure,
                        new[] { "No Record Found" });
                }

                return PackageAsOkResponse("GetNSCReport", result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }






        #endregion

        #region jvvnl
        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/GetNSCDashboard")]
        public async Task<IActionResult> GetNSCDashboard(string fromdate, string todate, string hierarchy)
        {
            try
            {
                var data = await service.GetNSCDashboardAsync(fromdate, todate, hierarchy);
                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/GetNSCDashboardDetails")]
        public IActionResult List([FromQuery] string filter, string type, string p_offhierarchy, string Search, string p_offhierarchy_name, [FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            try
            {
                IActionResult response = null;
                if (!string.IsNullOrEmpty(Search))
                {
                    DataSet ds = service.GetNSCDashboardDetailsByConsumerNOAsync(type,Search);
                    View view = BuildDetailView(ds);

                    if (view != null)
                    {
                        response = base.PackageAsOkResponse(Search, view);
                    }
                    else
                    {
                        response = base.PackageAsBadResponse(Search, OperationStatus.ValidationFailure, new string[] { $"No Record Found - {Search}" });
                    }
                }
                else
                {
                    RangeRequest request = BuildRangeRequest(filter);
                    response = base.GetNScListDownload(request,type, p_offhierarchy, p_offhierarchy_name, download, format);
                }

                return response;
                //DataSet dataset;
                //if (!string.IsNullOrWhiteSpace(consumerno))
                //{
                //    dataset = service.GetNSCDashboardDetailsByConsumerNOAsync(consumerno, type);
                //}
                //else
                //{
                //    dataset = service.GetNSCDashboardDetailsAsync(fromdate, todate, type, p_offhierarchy);
                //}

                //if (dataset == null || dataset.Tables.Count == 0 || dataset.Tables[0].Rows.Count == 0)
                //{
                //    var bad = base.PackageAsBadResponse(consumerno,OperationStatus.ValidationFailure, new string[] { "No Record Found" });
                //    return Ok(bad);
                //}
                //string jsonString = JsonConvert.SerializeObject(dataset.Tables[0]);
                //var view = BuildNscDashboardDetailView(jsonString);

                //return Ok(view);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/MeterInstallations/GetNSCDashboardL1L2")]
        public async Task<IActionResult> GetNSCDashboard(string gaaHierarchyType, string hierarchyCode, string dateFrom, string dateTo, string getData)
        {
            var data = await service.GetNSCDashboardAsyncL1l2(gaaHierarchyType, hierarchyCode, dateFrom, dateTo, getData);

            return Ok(data);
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
       
        protected NSCDashboardDetailsModel BuildDetailView(DataSet dataSet)
        {
            NSCDashboardDetailsModel view = null;

            if (dataSet != null && dataSet.Tables.Count > 0)
            {
                var table = dataSet.Tables[0];

                if (table.Rows.Count > 0)
                {
                    var row = table.Rows[0];

                    view = new NSCDashboardDetailsModel
                    {
                        ConsumerNo = row.Table.Columns.Contains("ConsumerNo") ? row.ReadString("ConsumerNo") : null,

                        ConsumerName = row.Table.Columns.Contains("ConsumerName")? row.ReadString("ConsumerName") : null,

                        Phase = row.Table.Columns.Contains("Phase")? row.ReadString("Phase") : null,

                        PaymentMode = row.Table.Columns.Contains("PaymentMode") ? row.ReadString("PaymentMode") : null,

                        InstallType = row.Table.Columns.Contains("InstallType") ? row.ReadString("InstallType") : null,

                        KNo = row.Table.Columns.Contains("KNo") ? row.ReadString("KNo") : null,

                        Zone = row.Table.Columns.Contains("Zone") ? row.ReadString("Zone") : null,

                        Circle = row.Table.Columns.Contains("Circle") ? row.ReadString("Circle") : null,

                        Division = row.Table.Columns.Contains("Division") ? row.ReadString("Division") : null,

                        SubDivision = row.Table.Columns.Contains("Subdivision")? row.ReadString("Subdivision") : null,

                        ValidationStatus = row.Table.Columns.Contains("UBSResponse")? row.ReadString("UBSResponse") : null,

                        SyncDate = row.Table.Columns.Contains("MeterSyncDate")? row.ReadNullableDateTime("MeterSyncDate") : null,

                        InstallStatus = row.Table.Columns.Contains("InstallationStatus")? row.ReadString("InstallationStatus") : null,

                        InstallDate = row.Table.Columns.Contains("InstallationTimestamp") ? row.ReadNullableDateTime("InstallationTimestamp") : null,

                        // PushStatus = row.Table.Columns.Contains("PushStatus") ? row.ReadString("PushStatus") : null,
                        PushStatus = row.Table.Columns.Contains("push_status") ? row.ReadString("push_status"): null,
                        PushSyncDate = row.Table.Columns.Contains("PushTimestamp") ? row.ReadNullableDateTime("PushTimestamp") : null,

                        SyncRemarks = row.Table.Columns.Contains("MeterSyncRemark")? row.ReadString("MeterSyncRemark") : null,

                        IsKNoAvailable = row.Table.Columns.Contains("KNoSynced")  ? row.ReadString("KNoSynced") : null,

                        KNoSyncDate = row.Table.Columns.Contains("KNoSyncDate") ? row.ReadNullableDateTime("KNoSyncDate") : null,

                        IsMeterKNoAvailable = row.Table.Columns.Contains("kno_received")? row.ReadString("kno_received") : null,

                        MeterKNoSyncDate = row.Table.Columns.Contains("kno_received_date") ? row.ReadNullableDateTime("kno_received_date") : null,

                        ApplicationId = row.Table.Columns.Contains("RequestId")? row.ReadString("RequestId") : null,

                        ApplicationDate = row.Table.Columns.Contains("RequestDateTime")? row.ReadNullableDateTime("RequestDateTime") : null,

                        MeterNo = row.Table.Columns.Contains("MtrNo")? row.ReadString("MtrNo") : null,

                       
                    };
                }
            }

            return view;
        }
        // New explicit Mapper designed around your specific database output columns
        private MemoryStream ExportToXlsxStream(List<NSCReportResponse> reportData)
        {
            // If you are using EPPlus 5+, you must set the LicenseContext
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var memoryStream = new MemoryStream();

            using (var package = new ExcelPackage(memoryStream))
            {
                var worksheet = package.Workbook.Worksheets.Add("NSC Report");

                // 1. Define Headers
                string[] headers = {
            "Serial No", "Application ID", "Application Date", "Zone Code", "Zone Name",
            "Circle Code", "Circle Name", "Division Code", "Division Name", "Subdivision Code",
            "Subdivision Name", "Consumer Name", "Installation Address", "Category Code",
            "Meter Code", "Meter Phase", "Asset Insert DateTime", "WFM Push DateTime",
            "WFM Response", "WFM Completion DateTime", "Jhatpat Push DateTime",
            "Account ID Received RMS", "Account ID Received DateTime", "Application Status", "Remarks"
        };

                // Write Headers to Row 1
                for (int i = 0; i < headers.Length; i++)
                {
                    worksheet.Cells[1, i + 1].Value = headers[i];
                    worksheet.Cells[1, i + 1].Style.Font.Bold = true; // Optional styling
                }

                // 2. Populate Data Rows
                int row = 2;
                foreach (var item in reportData)
                {
                    worksheet.Cells[row, 1].Value = item.SerialNo;
                    worksheet.Cells[row, 2].Value = item.ApplicationId;
                    worksheet.Cells[row, 3].Value = item.ApplicationDate?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 4].Value = item.ZoneCode;
                    worksheet.Cells[row, 5].Value = item.ZoneName;
                    worksheet.Cells[row, 6].Value = item.CircleCode;
                    worksheet.Cells[row, 7].Value = item.CircleName;
                    worksheet.Cells[row, 8].Value = item.DivisionCode;
                    worksheet.Cells[row, 9].Value = item.DivisionName;
                    worksheet.Cells[row, 10].Value = item.SubdivisionCode;
                    worksheet.Cells[row, 11].Value = item.SubdivisionName;
                    worksheet.Cells[row, 12].Value = item.ConsumerName;
                    worksheet.Cells[row, 13].Value = item.InstallationAddress;
                    worksheet.Cells[row, 14].Value = item.CategoryCode;
                    worksheet.Cells[row, 15].Value = item.MeterCode;
                    worksheet.Cells[row, 16].Value = item.MeterPhase;
                    worksheet.Cells[row, 17].Value = item.NscAssetInsertDateTime?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 18].Value = item.WfmPushDateTime?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 19].Value = item.WfmResponse;
                    worksheet.Cells[row, 20].Value = item.WfmCompletionDateTime?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 21].Value = item.JhatpatPushDateTime?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 22].Value = item.AccountIdReceivedRms;
                    worksheet.Cells[row, 23].Value = item.AccountIdReceivedDateTime?.ToString("yyyy-MM-dd HH:mm:ss");
                    worksheet.Cells[row, 24].Value = item.ApplicationStatus;
                    worksheet.Cells[row, 25].Value = item.Remarks;

                    row++;
                }

                // Optional: Auto-fit columns for nice layout
                worksheet.Cells[1, 1, row - 1, headers.Length].AutoFitColumns();

                package.Save();
            }

            memoryStream.Position = 0;
            return memoryStream;
        }
        private MemoryStream ExportToCsvStream(List<NSCReportResponse> reportData)
        {
            var memoryStream = new MemoryStream();

            using (var writer = new StreamWriter(memoryStream, Encoding.UTF8, 1024, leaveOpen: true))
            {
                // 1. Write headers
                writer.WriteLine(string.Join(",", new[] {
            "Serial No", "Application ID", "Application Date", "Zone Code", "Zone Name",
            "Circle Code", "Circle Name", "Division Code", "Division Name", "Subdivision Code",
            "Subdivision Name", "Consumer Name", "Installation Address", "Category Code",
            "Meter Code", "Meter Phase", "Asset Insert DateTime", "WFM Push DateTime",
            "WFM Response", "WFM Completion DateTime", "Jhatpat Push DateTime",
            "Account ID Received RMS", "Account ID Received DateTime", "Application Status", "Remarks"
        }));

                // 2. Write rows
                foreach (var item in reportData)
                {
                    writer.WriteLine(string.Join(",", new[] {
                EscapeCsv($"{item.SerialNo}"),
                EscapeCsv(item.ApplicationId?.ToString()),
                EscapeCsv(item.ApplicationDate?.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.ZoneCode),
                EscapeCsv(item.ZoneName),
                EscapeCsv(item.CircleCode),
                EscapeCsv(item.CircleName),
                EscapeCsv(item.DivisionCode),
                EscapeCsv(item.DivisionName),
                EscapeCsv(item.SubdivisionCode),
                EscapeCsv(item.SubdivisionName),
                EscapeCsv(item.ConsumerName),
                EscapeCsv(item.InstallationAddress),
                EscapeCsv(item.CategoryCode),
                EscapeCsv(item.MeterCode),
                EscapeCsv(item.MeterPhase),
                EscapeCsv(item.NscAssetInsertDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.WfmPushDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.WfmResponse),
                EscapeCsv(item.WfmCompletionDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.JhatpatPushDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.AccountIdReceivedRms),
                EscapeCsv(item.AccountIdReceivedDateTime?.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.ApplicationStatus),
                EscapeCsv(item.Remarks)
            }));
                }
            }

            memoryStream.Position = 0;
            return memoryStream;
        }

        // Helper to handle commas, quotes, and newlines inside data strings
        private string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";

            // If the value contains quotes, commas, or newlines, wrap it in quotes and escape internal quotes
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\r") || value.Contains("\n"))
            {
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }
            return value;
        }

        #endregion
    }
}