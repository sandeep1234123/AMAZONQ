using API.CustomeFilter;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data.Assets;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Asn1.Cms;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    // [Authorize]
    [ApiController]
    public class BulkImportController : BaseAssetMgmtController
    {
        private readonly IBulkImportService service;
        private readonly ILogger<BulkImportController> logger;

        public BulkImportController(IBulkImportService service, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<BulkImportController> logger)
        : base(service, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = service;
        }

        [HttpGet]
        [Route("api/AssetMgmt/BulkImport")]
        [Route("api/AssetMgmt/BulkImport/{fileName}")]
        public IActionResult List([FromRoute] string fileName, [FromQuery] string filter)
        {
            IActionResult result = null;

            if (!string.IsNullOrEmpty(fileName))
            {
                result = FetchFile(fileName);
            }
            else
            {
                RangeRequest request = this.BuildRangeRequest(filter);
                result = base.GetList(request);
            }

            return result;
        }


        [HttpGet]
        [Route("api/AssetMgmt/BulkImportLogList")]
        public IActionResult BulkImportLogList([FromQuery] string filter)
        {
            var pageReq = BuildRangeRequest(filter);
            var pageDt = service.GetBulkImportLogList(pageReq, false);

            var countReq = BuildRangeRequest(filter);
            var countDt = service.GetBulkImportLogList(countReq, true);
            var total = (countDt?.Rows.Count ?? 0) > 0 ? Convert.ToInt32(countDt.Rows[0][0]) : 0;

            return Ok(new { items = pageDt, totalRecords = total });
        }

        [HttpGet]
        [Route("api/AssetMgmt/GetBulkImportLogListForMeterByLogId")]
        public DataTable GetBulkImportLogListForMeterByLogId([FromQuery] int logid)
        {
            DataTable result = service.GetBulkImportLogListForMeterByLogId(logid);
            return result;
        }

        [HttpGet("api/AssetMgmt/BulkImport/GetAssetTemplates")]
        public IActionResult GetAssetType()
        {
            IActionResult response = null;
            try
            {
                List<BulkUploadAsset> result = service.GetAssetTypes();
                response = base.PackageAsOkResponse(null, result);
            }
            catch (Exception ex)
            {
                response = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { ex.Message });
            }

            return response;
        }

        [HttpGet("api/AssetMgmt/BulkImport/GetAssetSampleFile")]
        public IActionResult GetAssetSampleFile(string assestType)
        {
            MemoryStream dataStream = service.GetAssetTypeByName(assestType);
            return File(dataStream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{assestType}.xlsx");
        }

        [HttpPost("api/AssetMgmt/BulkImport/UploadAssetFile")]
        public IActionResult UploadAssetFile(IFormFile file, [FromForm] string assetType)
        {
            IActionResult response = null;

            try
            {
                if (file is null || file.Length == 0 || string.IsNullOrEmpty(assetType))
                {
                    string parameter = string.IsNullOrEmpty(assetType) ? "assetType" : "file";
                    throw new System.ArgumentNullException($"Value cannot be null. Parameter name: {parameter}"); ;
                }

                string result = service.SaveImportFile(file, assetType);

                response = base.PackageAsOkResponse(assetType, result);
            }
            catch (ServiceValidationException ex)
            {
                response = PackageAsBadResponse(null, OperationStatus.ValidationFailure, ex.ValidationErrors);
            }
            catch (Exception exception)
            {
                response = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { exception.Message });
            }

            return response;
        }

        [HttpPost]
        [Route("api/AssetMgmt/BulkImport/Import")]
        public IActionResult Post()
        {
            IActionResult response = null;
            AssetsRequest assetsRequest = service.GetUploadFileForProcess();
            if (assetsRequest != null)
            {
                response = base.AddResource(assetsRequest);
            }
            else
            {
                response = base.PackageAsOkResponse(null, null);
            }

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/BulkImport/Search")]
        public IActionResult SearchBulkImport([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeSearchRequest(filter);
            DataTable dataTable = service.Search(request);

            return base.PackageAsOkResponse(request, dataTable);
        }

        [HttpPost]
        [Route("api/AssetMgmt/BulkImport/RunImportAssetDataService")]
        public IActionResult RunImportAssetDataService()
        {
            service.ImportAssetDataService();

            return base.PackageAsOkResponse(null, null);
        }


        [HttpPost]
        [Route("api/AssetMgmt/BulkImport/RunImportAssetDataServiceFromJson")]
        [BasicAuth]
        [ServiceFilter(typeof(IpWhitelistFilter))]
        public async Task<IActionResult> RunImportAssetDataServiceFromJson([FromBody] List<MeterData> meters)
        {
            if (meters == null || !meters.Any())
                return BadRequest("No data provided.");

            string clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await service.InsertMeterBulkAsync(meters,clientIp);
            return Ok(result);
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            if (dataTable.Columns.Count > 1)
            {
                dataTable.Columns["Status"].SetIsLink(true);
                dataTable.Columns["Status"].SetNeedHover(true);

                dataTable.Columns["UploadedDateTime"].SetFormat("DateTime");
                dataTable.Columns["ImportStartDate"].SetFormat("DateTime");
                dataTable.Columns["ImportEndDate"].SetFormat("DateTime");
                dataTable.Columns["Remark"].ColumnMapping = MappingType.Hidden;
                dataTable.Columns.Remove("UploadedBy");
                dataTable.Columns.Add("UploadedBy", typeof(string));
                foreach (DataRow dr in dataTable.Rows)
                {
                    dr["UploadedBy"] = "Admin";
                }

                actions = actions ?? new List<Actions>();
                actions.Add(new Actions { Label = "Download", ActionName = "Download" });
            }

            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            const string filterKeyCreatedDateFrom = "createdDateFrom";
            const string filterKeyCreatedDateTo = "createdDateTo";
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
                    { filterKeyCreatedDateFrom, System.DateTime.Now.Date.AddDays(-60)},
                     { filterKeyCreatedDateTo, System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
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

            return rangeRequest;
        }

        private RangeRequest BuildRangeSearchRequest(string base64JsonString)
        {
            RangeRequest rangeRequest = null;

            rangeRequest = base.BuildRangeRequest(base64JsonString);
            rangeRequest.Start = 1;
            rangeRequest.End = 10;

            logger.LogInformation($"Search - {JsonSerializer.Serialize(rangeRequest)}");

            ExtractDateFilters(rangeRequest.Filters);

            return rangeRequest;
        }

        private IActionResult FetchFile(string fileName)
        {
            IActionResult result = null;
            try
            {
                var fileDetails = service.GetImportFileDetails(fileName);
                if (fileDetails.Rows.Count > 0)
                {
                    string downloadFileName = fileDetails.Rows[0].ReadString("FileName");
                    string completeFilePath = fileDetails.Rows[0].ReadString("FilePath");

                    new FileExtensionContentTypeProvider().TryGetContentType(downloadFileName, out string contentType);
                    result = PhysicalFile(completeFilePath, contentType ?? "application/octet-stream", downloadFileName);
                }
                else
                {
                    throw new FileNotFoundException($"File Name: '{fileName}' not found");
                }
            }
            catch (FileNotFoundException ex)
            {
                result = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { ex.Message });
            }
            catch (Exception exception)
            {
                result = PackageAsBadResponse(null, OperationStatus.Failure, new string[] { exception.Message });
            }

            return result;
        }
    }
}
