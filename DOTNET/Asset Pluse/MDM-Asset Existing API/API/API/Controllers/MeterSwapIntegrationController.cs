using API.Validation;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.Model;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;
using static Dapper.SqlMapper;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace API.Controllers
{
    [ApiController]
    [Route("api/AssetMgmt/MeterSwapIntegration")]
    public class MeterSwapIntegrationController : BaseAssetMgmtController
    {
        private readonly IMeterSwapIntegrationService service;
        private readonly ILogger<HierarchyIntegartionController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;


        public MeterSwapIntegrationController(IMeterSwapIntegrationService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<HierarchyIntegartionController> logger)
        : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        [HttpPost("Integration")]
        public async Task<IActionResult> SyncHierarchyForOfficeNetworkWithMeterAsync([FromBody]  MeterSwapRequestModel request)
        {
            DefaultResponse responsePacket = new DefaultResponse();
            OperationDetails op = new OperationDetails();
            responsePacket.Title = Title;
            

            var validation = MeterSwapValidation.ValidateMeterSwapRequest(request);

            if (validation != null)
            {
                responsePacket.Data = validation.Messages;
                op.Status = validation.Status;
                op.Messages = ["Request validation failed"];
                op.Date = DateTime.Now;
                responsePacket.Operation = op;
                return BadRequest(responsePacket);
            }
            try
            {
                var body = await new StreamReader(Request.Body).ReadToEndAsync();
                //logger.LogInformation("Received hierarchy change request | RequestId: | Payload: {Payload}",
                //  JsonSerializer.Serialize(requests));
                //var responseList = new ConcurrentBag<object>();
                //var tasks = request.Select(async req =>
               // {
                  var response = await service.SaveMeterSwapAsync(request);
                //});

                responsePacket.Data = response;
                responsePacket.Operation = new OperationDetails
                {
                    Status = response.StatusRemarks.ToLower().Contains("failed") ? OperationStatus.Failure : OperationStatus.Success,
                    Messages = [response.StatusRemarks],
                    Date = DateTime.Now
                };

                if(responsePacket.Operation.Status == OperationStatus.Failure)
                {
                    return BadRequest(responsePacket);
                }

                return Ok(responsePacket);
            }
            catch (Exception ex)
            {
                //var statusRemarks = "Failed";
                logger.LogError(ex, "Error processing hierarchy changes | RequestId:");

                responsePacket.Operation = new OperationDetails
                {
                    Status = OperationStatus.Failure,
                    Messages = ["An error occurred while processing the request. " + (ex?.ToString())],
                    Date = DateTime.Now
                };
                return StatusCode(500, responsePacket);

                //return StatusCode(500, new
                //{
                //    statusCode = 500,
                //    message = "An error occurred while processing the request. " +
                //              (ex?.ToString()),
                //    statusRemarks
                //});
            }
        }
    }
}
