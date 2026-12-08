using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Providers.Repository.Data.DTOs.Request;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    public class ChangeLogController : BaseAssetMgmtController
    {
        private readonly IChangeLogService service;
        private readonly ILogger<ChangeLogController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;

        public ChangeLogController(IChangeLogService installationService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<ChangeLogController> logger)
        : base(installationService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = installationService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
        }

        [HttpPost("api/changelog/search")]
        public async Task<IActionResult> SearchChangeLogs([FromBody] ChangeLogRequest request)
        {
            try
            {
                // If no request is provided, use default values
                if (request == null)
                {
                    request = new ChangeLogRequest();
                }

                var logs = await service.GetAllChangeLogsAsync(request);
                return Ok(logs);
            }
            catch (System.Exception ex)
            {
                logger.LogError(ex, "Error occurred while searching change logs with parameters: PageNumber={PageNumber}, PageSize={PageSize}, ChangeType={ChangeType}, Status={Status}, FromDate={FromDate}, ToDate={ToDate}", 
                    request?.PageNumber, request?.PageSize, request?.ChangeType, request?.Status, request?.FromDate, request?.ToDate);
                return StatusCode(500, "An error occurred while searching change logs");
            }
        }
    }
}
