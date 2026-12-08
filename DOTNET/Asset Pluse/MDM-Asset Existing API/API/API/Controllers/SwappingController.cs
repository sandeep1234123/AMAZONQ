using API.CustomeFilter;
using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.SPM.Data;
using BusinessIntelligence.SPM.Data.Request;
using BusinessIntelligence.SPM.Data.Response;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Logging;
using Genus.IoT.Essentials.Services;
using Genus.IoT.Essentials.Web;
using Genus.IoT.Essentials.Web.Views;
using Genus.IoT.Integration;
using iText.StyledXmlParser.Jsoup.Parser;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using NLog;
using Org.BouncyCastle.Ocsp;
using Providers;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;
using WS_NotificationService.Interfaces;
using static BusinessIntelligence.MyProvider.Data.Assets.Model.ResourceResponse;

namespace API.Controllers
{
    //[Authorize]
    public class SwappingController : BaseAssetMgmtController
    {
        private readonly ISwappingMeterService service;
        private readonly ImdmMtrngModeService imdmMtrngModeService;
        private readonly ILogger<InitialMasterController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        private readonly IAuthService authService;
        private readonly IConsumerManagementService consumerManagementService;
        public SwappingController(ISwappingMeterService swappingMeterService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<InitialMasterController> logger, IAuthService authService, ImdmMtrngModeService imdmMtrngModeService, IConsumerManagementService consumerManagementService)
      : base(swappingMeterService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = swappingMeterService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
            this.authService = authService;
            this.imdmMtrngModeService = imdmMtrngModeService;
            this.consumerManagementService = consumerManagementService;
        }
        [HttpGet]
        [Route("api/AssetMgmt/SwappingMeterList/{value?}")]
        public IActionResult SwappingMeterList([FromRoute]  string value, [FromQuery] int pageNo = 1,[FromQuery] int pageSize = 10)
        {
           var result = service.GetSwappingMeterList(value,pageNo,pageSize);
            return Ok(result);
        }

        [HttpGet]
        [Route("api/AssetMgmt/OperationDropDown")]
        public IActionResult OperationDropDown()
        {
            var result = service.GetOperationList();
            return Ok(result);
        }        
    }
}
