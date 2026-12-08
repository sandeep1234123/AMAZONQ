using BusinessIntelligence;
using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.JsonPatch.Adapters;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Providers.AdapterFactory;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;


namespace API.Controllers
{
    //[Authorize]
    public class CommonController : BaseAssetMgmtController
    {
        private readonly ILogger<CommonController> _logger;
        private readonly ReadConfigurationfile readConfigurationfile;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly SysConfiguration _config;
        private readonly ICommonService commonService;
        private readonly IInitialMasterService service;
        private readonly Providers.AdapterFactory.IAdapterFactory adapterFactory;//DI for Adapter



        public CommonController( ReadConfigurationfile readConfigurationfile, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<CommonController> logger, IConsumerManagementService consumerManagementService, IInitialMasterService service, IOptions<SysConfiguration> options, ICommonService commonService, Providers.AdapterFactory.IAdapterFactory adapterFactory)
        : base(null, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            _logger = logger;
            this.readConfigurationfile = readConfigurationfile;
            this.consumerManagementService = consumerManagementService;
            this.service = service;
            _config = options.Value;
            this.commonService = commonService;
            this.adapterFactory = adapterFactory;//Assign 
        }


        #region CommonParameterSyncWithDiffrentSystemController

        [HttpGet]
        [Route("api/Common/Parameter/ProcessGetAll")]
        public async Task<IActionResult> ProcessGetAll()
        {
            try
            {
                var data = await service.getDataRequestOnBoardingAsync("Received");

                if (data == null || !data.Any())
                    return NotFound("No data found");

                var allSources = Enum.GetValues(typeof(SourceType)).Cast<SourceType>();

                int maxParallelism = 10; //tune this (5–20 based on system capacity)

                using var semaphore = new SemaphoreSlim(maxParallelism);

                var tasks = new List<Task>();

                foreach (var source in allSources)
                {
                    foreach (var request in data)
                    {
                        tasks.Add(ProcessSingleRequestAsync(source, request, semaphore));
                    }
                }

                await Task.WhenAll(tasks);

                return Ok("Processed Successfully for all sources");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessGetAll");
                return StatusCode(500, "Internal Server Error");
            }
        }
        private async Task ProcessSingleRequestAsync(SourceType source, dynamic request, SemaphoreSlim semaphore)
        {
            await semaphore.WaitAsync();

            try
            {
                var adapter = adapterFactory.GetAdapter(source.ToString(), request.ServiceType);

                var commonRequest = await adapter.ConvertAsync(request);

                await commonService.Process(commonRequest);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning($"Skipped Source: {source}, RequestID: {request.RequestID} - {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error Source: {source}, RequestID: {request.RequestID}");
            }
            finally
            {
                semaphore.Release();
            }
        }

        [HttpPost("api/Common/Parameter/Process")]
        public async Task<IActionResult> ProcessData(
        [FromBody] OnboardingRequest request,
        [FromQuery] string source)
        {
            try
            {
                var adapter = adapterFactory.GetAdapter(source, request.ServiceType);

                var commonRequest = await adapter.ConvertAsync(request);

                await commonService.Process(commonRequest);

                return Ok("Processed Successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessData");
                return StatusCode(500, "Internal Server Error");
            }
        }
        #endregion

        [HttpGet]
        [Route("api/AssetMgmt/Common/CultureData/{cultureName}")]
        public IActionResult CultureData([FromRoute] string cultureName)
        {
            IActionResult response = null;
            if (!string.IsNullOrEmpty(cultureName))
            {
                string culture = cultureName.Split('-').ToList().FirstOrDefault();
                string json = readConfigurationfile.GetJson($"{culture}-MasterData");
                object jsonObject = JsonConvert.DeserializeObject(json);
                response = Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
            }

            return response;
        }

        [HttpGet]
        [Route("api/AssetMgmt/Common/UserProfile")]
        public IActionResult UserProfile()
        {
            string json = readConfigurationfile.GetJson("date-MasterData");
            object jsonObject = JsonConvert.DeserializeObject(json);
            return Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
        }

        [HttpGet]
        [Route("api/AssetMgmt/Common/Notification")]
        public IActionResult Notification()
        {
            string json = readConfigurationfile.GetJson("Notification");
            object jsonObject = JsonConvert.DeserializeObject(json);
            return Content(jsonObject.ToString(), "application/json", Encoding.UTF8);
        }

        [HttpGet("Internal-Server-Error")]
        public IActionResult InternalServerError()
        {
            return StatusCode(500, "Internal Server Error");
        }

        [HttpGet("UnAuthorized")]
        public IActionResult Unauthorize()
        {
            return StatusCode(401, "Unauthorized");
        }

        [HttpGet("forbidden")]
        public IActionResult Forbidden()
        {
            return StatusCode(403, "Forbidden");
        }



    }
}
