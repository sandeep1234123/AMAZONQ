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
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    // [Authorize]
    public class DeviceController : BaseAssetMgmtController
    {
        private readonly IDeviceService _service;
        private readonly ILogger<DeviceController> _logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly MeterInstallationWorkFlow masterInstallationWorkFlow;
        private readonly ApplicationUser user;
        private readonly ImdmMtrngModeService imdmMtrngModeService;
        public DeviceController(IDeviceService deviceService, MasterDataConfiguration masterDataConfiguration, MeterInstallationWorkFlow masterInstallationWorkFlow, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<DeviceController> logger, ImdmMtrngModeService imdmMtrngModeService)
            : base(deviceService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this._logger = logger;
            this._service = deviceService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.masterInstallationWorkFlow = masterInstallationWorkFlow;
            this.user = user;
            this.imdmMtrngModeService = imdmMtrngModeService;
        }

        /// <summary>
        /// Gateway and Smart NIC/MEG Installation Payload Integration between WFM and MDM
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [BasicAuth]
        [HttpPost]
        [Route("api/AssetMgmt/Meter/device/install")]
        public async Task<IActionResult> InstallDevice([FromBody] DeviceInstallationRequestDto request)
        {
            try
            {
                if (!ModelState.IsValid)
                    return BadRequest(ModelState);

                var command = _service.MapDeviceInstallationRequest(request); // or call service

                var result = await _service.InstallDeviceAsync(command);

                if (!result.Success)
                    return BadRequest(result.Message);

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in api/AssetMgmt/Meter/device/install");

                return StatusCode(StatusCodes.Status500InternalServerError,
                    new
                    {
                        Success = false,
                        Message = ex.Message
                    });
            }
        }


        [HttpGet]
        [Route("api/AssetMgmt/TotalGateway")]
        public IActionResult TotalGateway()
        {
            var result = _service.TotalGateway();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/GatewayList/{deviceType}/{fromdate}")]
        public IActionResult GatewayList([FromRoute] string deviceType, [FromRoute] string fromdate)
        {
            var result = _service.GetGatewayList(deviceType, fromdate);
            return Ok(result);
        }
        [HttpGet]
        [Route("api/AssetMgmt/GenerateGatewayExcel")]
        public IActionResult GenerateGatewayExcel()
        {
            var result = _service.DownloadGatewayList();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/TotalNSC")]
        public IActionResult TotalNSC()
        {
            var result = _service.TotalNSC();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/TotalNSCJhatpat")]
        public IActionResult TotalNSCJhatpat()
        {
            var result = _service.TotalNSCJhatpat();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/TotalMCO")]
        public IActionResult TotalMCO()
        {
            var result = _service.TotalInitialMaster();
            return Ok(result);
        }
        [HttpGet]
        [Route("api/AssetMgmt/TotalMCOSMTOSM")]
        public IActionResult TotalMCOSMTOSM()
        {
            var result = _service.TotalInitialMasterSMTOSM();
            return Ok(result);
        }
        

        [HttpGet]
        [Route("api/AssetMgmt/TotalMI")]
        public IActionResult TotalMI()
        {
            var result = _service.TotalMI();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/TotalInitialMasterSync")]
        public IActionResult TotalInitialMasterSync()
        {
            var result = _service.TotalInitialMasterSync();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/TotalNSCTOWFM")]
        public IActionResult TotalNSCTOWFM()
        {
            var result = _service.TotalNSCTOWFM();
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/NSCList/{deviceType}")]
        public IActionResult NSCList([FromRoute] string deviceType)
        {
            var result = _service.GetNSCList(deviceType);
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/MCOList/{deviceType}")]
        public IActionResult MCOList([FromRoute] string deviceType)
        {
            var result = _service.GetMCOList(deviceType);
            return Ok(result);
        }
        [HttpGet]
        [Route("api/AssetMgmt/MIList/{deviceType}")]
        public IActionResult MIList([FromRoute] string deviceType)
        {
            var result = _service.GetMIList(deviceType);
            return Ok(result);
        }
        [HttpGet]
        [Route("api/AssetMgmt/InitialMasterSyncList/{deviceType}")]
        public IActionResult InitialMasterSyncList([FromRoute] string deviceType)
        {
            var result = _service.GetInitialMasterSyncList(deviceType);
            return Ok(result);
        }
    }
}
