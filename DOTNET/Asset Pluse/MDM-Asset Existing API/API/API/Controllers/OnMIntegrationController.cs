using API.CustomeFilter;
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
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Providers;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    [Route("api/AssetMgmt/onm")]
    public class OnMIntegrationController : BaseAssetMgmtController
    {
        private readonly IOnMIntegrationService _service;
        private readonly ILogger<OnMIntegrationController> _logger;
        //private readonly MasterDataConfiguration masterDataConfiguration;
        //private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        //private readonly ApplicationUser user;
        //private readonly ImdmMtrngModeService imdmMtrngModeService;
        public OnMIntegrationController(IOnMIntegrationService deviceService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<OnMIntegrationController> logger, ImdmMtrngModeService imdmMtrngModeService)
            : base(deviceService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this._logger = logger;
            this._service = deviceService;
            //this.masterDataConfiguration = masterDataConfiguration;
            //this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            //this.user = user;
            //this.imdmMtrngModeService = imdmMtrngModeService;
        }
         
        /// <summary>
        /// Processes Partial O&M integration between WFM and MDM.
        /// </summary>
        [HttpPost("v1/partial")]
        [BasicAuth]
        public async Task<IActionResult> ProcessPartialOnMAsync(
        [FromBody] JsonElement request,
        CancellationToken cancellationToken)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                //var command = _service.MapDeviceInstallationRequest(request); // or call service

                var result = await _service.ProcessPartialOnMAsync(request, cancellationToken);

                if (!result.Success)
                    return BadRequest(result.Message);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in api/AssetMgmt/onm/v1/partial");

                return StatusCode(StatusCodes.Status500InternalServerError,
                    new
                    {
                        Success = false,
                        Message = ex.Message
                    });
            }
        }
         
    }
}
