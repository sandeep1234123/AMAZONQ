using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.DTOs.Enum;
using System;
using System.Linq;

using System.Threading.Tasks;
using WS_NotificationService.Interfaces;


namespace API.Controllers
{
    //[Authorize]
    public class InitialSyncIntegretion : BaseAssetMgmtController
    {
        private readonly ILogger<CommonController> _logger;
        private readonly ReadConfigurationfile readConfigurationfile;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly SysConfiguration _config;
        private readonly ICommonService commonService;
        private readonly IInitialMasterService service;
        private readonly Providers.AdapterFactory.IAdapterFactory adapterFactory;//DI for Adapter


        public InitialSyncIntegretion(ReadConfigurationfile readConfigurationfile, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<CommonController> logger, IConsumerManagementService consumerManagementService, IInitialMasterService service, IOptions<SysConfiguration> options, ICommonService commonService, Providers.AdapterFactory.IAdapterFactory adapterFactory)
        : base(null, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            _logger = logger;
            //this.readConfigurationfile = readConfigurationfile;
            this.consumerManagementService = consumerManagementService;
            //this.service = service;
            _config = options.Value;
            this.commonService = commonService;
            this.adapterFactory = adapterFactory;//Assign 
        }


        #region CommonParameterSyncWithDiffrentSystemController
        /// <summary>
        /// Processes Incremental Initial Master Sync data.
        /// Supported Utilities:
        ///     • UPPCL
        ///     • CSPDCL
        /// Future utilities can be added without changing
        /// the controller because all utility-specific mapping
        /// is handled in the database layer.
        /// </summary>
        [HttpGet]
        [Route("api/Common/Parameter/ProcessWfmInitialsync")]
        public async Task<IActionResult> ProcessWfmInitialsync() ////for incremental data UPPCL / CSPDCL
        {
            try
            {
                var amispcode = _config.AMISPCode;
                var data = await commonService.GetData(amispcode);

                if (data == null || !data.Any())
                    return NotFound("No data found");

                if (!Enum.TryParse<UtilitySourceType>(
                        amispcode,
                        true,
                        out var source))
                {
                    return BadRequest($"Invalid AMISPCode: {amispcode}");
                }

                /* 
                 Process records in batches.
                 Batch processing prevents:
                 • Database spikes
                 • High memory consumption
                 • Long-running HTTP requests 
                */
                await ProcessBatchRequestAsync(source, data);
                _logger.LogInformation("Incremental Sync completed successfully. Utility={Utility}, Records={Count}", source, data.Count);
                return Ok($"Processed {data.Count} records successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while processing Incremental Initial Master Sync.");
                return StatusCode(StatusCodes.Status500InternalServerError, "Internal Server Error");
            }
        }


        [HttpGet]
        [Route("api/Common/Parameter/ProcessWfmknoUpdate")]
        public async Task<IActionResult> ProcessWfmknoUpdate() ////for knoUpdate UPPCL
        {
            try
            {
                var data = await commonService.GetDataknoUpdate();

                if (data == null || !data.Any())
                    return NotFound("No data found");

                var amispcode = _config.AMISPCode;

                if (!Enum.TryParse<UtilitySourceType>(
                        amispcode,
                        true,
                        out var source))
                {
                    return BadRequest($"Invalid AMISPCode: {amispcode}");
                }

                await ProcessBatchRequestAsyncknoUpdate(source, data);

                return Ok($"Processed {data.Count} records successfully");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ProcessWfmInitialsync");
                return StatusCode(500, "Internal Server Error");
            }
        } 

        [HttpGet("api/mdm-wfm/onboarding-trend")] 
        public async Task<IActionResult> GetOnboardingTrend()
        {
            try
            {
                var result = await commonService.GetOnboardingTrendAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new
                    {
                        Success = false,
                        Message = ex.Message
                    });
            }
        }

        [HttpGet("api/mdm-wfm/mdm-onboarding-trend-details")]
        public async Task<IActionResult> GetOnboardingTrendDetails( [FromQuery] string type,[FromQuery(Name = "ack_failed")] bool? ackFailed = null)
        {
            try
            {
                var result = await commonService.GetOnboardingTrendDetailsAsync(
                    type,
                    ackFailed);

                return Content(result, "application/json");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Success = false,
                    Message = ex.Message
                });
            }
        }

        [HttpGet("api/mdm-wfm/mdm-onboarding-trend-details-l1l2")] 
        public async Task<IActionResult> GetOnboardingTrendDetailsl1l2( [FromQuery] string type,[FromQuery] string status)
        {
            try
            {
                var result = await commonService.GetOnboardingTrendDetailsAsyncl1l2(
                    type,
                    status);

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new
                    {
                        Success = false,
                        Message = ex.Message
                    });
            }
        }

        private async Task ProcessBatchRequestAsync(UtilitySourceType source, object data)
        {
            try
            {
                string adapterSource = source switch
                {
                    UtilitySourceType.DV02 => UtilitySourceType.UPPCL.ToString(),
                    UtilitySourceType.KE01 => UtilitySourceType.UPPCL.ToString(),
                    UtilitySourceType.PU03 => UtilitySourceType.UPPCL.ToString(),
                    UtilitySourceType.CSPDCL => "CSPDCL",
                    _ => source.ToString()
                };

                var adapter = adapterFactory.GetWFMAdapter(adapterSource);

                var commonRequests = await adapter.ConvertAsync(data);

                await commonService.WFMProcess(
                    commonRequests,
                    adapterSource);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    $"Error processing batch for source {source}");
            }
        }


        private async Task ProcessBatchRequestAsyncknoUpdate(UtilitySourceType source, object data)
        {
            try
            {
                string adapterSource = source switch
                {
                    UtilitySourceType.DV02 => UtilitySourceType.UPPCL.ToString(),
                    UtilitySourceType.KE01 => UtilitySourceType.UPPCL.ToString(),
                    UtilitySourceType.PU03 => UtilitySourceType.UPPCL.ToString(),
                    _ => source.ToString()
                };

                var adapter = adapterFactory.GetWFMknoUpdate(adapterSource);

                var commonRequests = await adapter.ConvertAsyncknoUpdate(data);

                await commonService.WFMknoUpdateProcess( commonRequests,adapterSource);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    $"Error processing batch for source {source}");
            }
        }

        #endregion

    }
}
