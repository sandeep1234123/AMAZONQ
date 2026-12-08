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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class ConsumerMobileUpdateController : BaseAssetMgmtController
    {
        private readonly IConsumerManagementService service;
        private readonly ILogger<ConsumerMobileUpdateController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;
        public ConsumerMobileUpdateController(IConsumerManagementService consumerManagementService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<ConsumerMobileUpdateController> logger)
            : base(consumerManagementService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = consumerManagementService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Consumer/{consumerNumber}")]
        public IActionResult GetConsumerMobileInfo([FromRoute] string consumerNumber)
        {
            if (string.IsNullOrWhiteSpace(consumerNumber))
                return BadRequest("Consumer number is required");

            var consumer = service.GetConsumerMobileInfo(consumerNumber);

            if (consumer == null)
                return NotFound("Consumer not found");

            var response = new
            {
                consumerNumber = consumer.ConsumerNumber,
                existingMobile = consumer.MobileNumber,
                isAppRegistered = consumer.IsAppRegistered,
                jioConsumerStatus = consumer.JioConsumerStatus
            };

            return Ok(response);
        }


        [HttpPut]
        [Route("api/AssetMgmt/Consumer/Update")]
        public IActionResult UpdateConsumerMobileInfo([FromBody] ConsumerMobileUpdateInfoDto request)
        {
            if (request == null)
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_REQUEST",
                    "Request body cannot be null"));
            }

            ApiResponse response = service.UpdateConsumerMobileInfo(request);

            if (response.IsSuccess)
            {
                return Ok(response); // 200
            }

            // Map business errors to HTTP status codes
            return response.ErrorCode switch
            {
                "INVALID_MOBILE" => BadRequest(response),     // 400
                "CONSUMER_NOT_FOUND" => NotFound(response),       // 404
                "UPDATE_NOT_ALLOWED" => Conflict(response),       // 409
                _ => StatusCode(500, response) // 500
            };
        }

        [HttpPut]
        [Route("api/AssetMgmt/Consumer/BulkUpdate")]
        public IActionResult BulkUpdateConsumerMobile([FromForm] IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_FILE",
                    "CSV file is required"));
            }

            if (!Path.GetExtension(file.FileName)
                .Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(ApiResponse.Fail(
                    "INVALID_FILE_TYPE",
                    "Only .csv files are supported"));
            }

            return Ok(service.BulkUpdateConsumerMobile(file));
        }

        [HttpGet]
        [Route("api/AssetMgmt/Consumer/BulkUpdateResult/{fileName}")]
        public IActionResult DownloadBulkUpdateResult(string fileName)
        {
            try
            {
                // Construct the full file path
                var filePath = Path.Combine("BulkResults", fileName);

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound("Result file not found");
                }

                var fileBytes = System.IO.File.ReadAllBytes(filePath);
                return File(fileBytes, "text/csv", fileName);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error downloading file");
            }
        }

        [HttpGet]
        [Route("api/AssetMgmt/Consumer/MobileUpdateAudit")]
        public IActionResult List([FromQuery] string filter,[FromQuery] bool download = false, [FromQuery] string format = "xls")
        {
            IActionResult response = null;

            RangeRequest request = this.BuildRangeRequest(filter);
            response = base.GetListDownload(request, download, format);

            return response;
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
            const string filterKeyFrom = "auditDateFrom";
            const string filterKeyTo = "auditDateTo";

            RangeRequest rangeRequest = null;
            Dictionary<string, object> filters = null;

            if (string.IsNullOrWhiteSpace(base64JsonString))
            {
                filters = new Dictionary<string, object>()
                    {
                        { filterKeyFrom, DateTime.Now.Date.AddDays(-90) },
                        { filterKeyTo, DateTime.Now.Date.AddDays(1).AddSeconds(-1) }
                    };

                rangeRequest = base.BuildRangeRequest(
                    null, 1, 20, null, null, filters);
            }
            else
            {
                rangeRequest = base.BuildRangeRequest(base64JsonString);
                filters = rangeRequest.Filters;

                if (filters != null)
                {
                    if (filters.ContainsKey(filterKeyFrom))
                        filters[filterKeyFrom] =
                            GetDateTimeFromJsonFixFormat(filters[filterKeyFrom].ToString());

                    if (filters.ContainsKey(filterKeyTo))
                    {
                        var toDate = Convert.ToDateTime(filters[filterKeyTo])
                            .AddDays(1).AddSeconds(-1);
                        filters[filterKeyTo] =
                            GetDateTimeFromJsonFixFormat(toDate.ToString("o"));
                    }
                }
            }

            return rangeRequest;
        }
    }
}
