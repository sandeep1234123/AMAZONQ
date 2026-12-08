using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.Mapper;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using NLog.Filters;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class ReportsController : BaseAssetMgmtController
    {
        private readonly IReportsService service;
        private readonly ILogger<MeterInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        private readonly IMeterInstallationMapper _mapper;
        public ReportsController(IReportsService reportService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, IMeterInstallationMapper meterInstallationMapper, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterInstallationController> logger)
       : base(reportService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = reportService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
            this._mapper = meterInstallationMapper;
        }

        [HttpGet]
        [Route("api/AssetMgmt/MasterDataReports")]
        //[Route("api/AssetMgmt/Reports/{meterNumber}")]
        public async Task<IActionResult> getMasterDataReport([FromQuery] string offHierarchy, [FromQuery] string phaseType, [FromQuery] string todType, [FromQuery] string meteringType, [FromQuery] string reportType, [FromQuery] string isSyncReq, [FromQuery] string searchType, [FromQuery] string searchText, [FromQuery] bool download = false, [FromQuery] string format = "csv", [FromQuery] int page = 0, [FromQuery] int pagesize = 500)
        {
            //IActionResult response = null;
            try
            {
                //RangeRequest request = this.BuildRangeRequest(requestfilters);
                DataTable reportData = service.getMasterDataReport(offHierarchy, phaseType, todType, meteringType, reportType, isSyncReq, searchType, searchText, download, format, page, pagesize);

                if (reportData == null || reportData.Rows.Count == 0)
                {
                    return NotFound(new
                    {
                        message = "No data found."
                    });
                }

                //return Ok(reportData);

                int totalCount = 0;

                if (reportData.Rows.Count > 0 && reportData.Columns.Contains("total_count"))
                {
                    totalCount = Convert.ToInt32(reportData.Rows[0]["total_count"]);
                    reportData.Columns.Remove("total_count");
                }

                if (!download)
                    return Ok(new
                    {
                        data = reportData,
                        totalCount = totalCount,
                        page = page,
                        pageSize = pagesize
                    });

                // ✅ Stream CSV directly (Best Performance)
                Response.ContentType = "text/csv";
                Response.Headers.Add("Content-Disposition", $"attachment; filename=MasterDataReport_{DateTime.Now:yyyyMMddHHmmss}.csv");

                await using var writer = new StreamWriter(Response.Body);

                // Write Header
                var columnNames = reportData.Columns
                                            .Cast<DataColumn>()
                                            .Select(col => col.ColumnName);

                await writer.WriteLineAsync(string.Join(",", columnNames));

                // Write Rows
                foreach (DataRow row in reportData.Rows)
                {
                    var fields = row.ItemArray.Select(field =>
                        $"\"{field?.ToString()?.Replace("\"", "\"\"")}\"");

                    await writer.WriteLineAsync(string.Join(",", fields));
                }

                await writer.FlushAsync();

                return new EmptyResult();

                
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "An error occurred while processing the request.",
                    error = ex.Message
                });
            }
        }

    }
}
