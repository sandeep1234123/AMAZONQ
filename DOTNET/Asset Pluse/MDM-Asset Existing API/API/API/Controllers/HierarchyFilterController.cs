using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.Mapper;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Threading.Tasks;
using WS_NotificationService.Interfaces;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HierarchyFilterController : BaseAssetMgmtController
    {
        private readonly IHierarchyFilterService service;
        private readonly ILogger<MeterInstallationController> logger;
        private readonly MasterDataConfiguration masterDataConfiguration;
        private readonly SysConfiguration sysConfiguration;
        private readonly ApplicationUser user;
        private readonly IMeterInstallationMapper _mapper;
        public HierarchyFilterController(IHierarchyFilterService hierarchyFilterService, MasterDataConfiguration masterDataConfiguration, IOptions<SysConfiguration> sysConfiguration, INotificationPublisher notificationPublisher, IMeterInstallationMapper meterInstallationMapper, NotificationConfigurations notificationConfigurations, ApplicationUser user, IConfiguration configuration, ILogger<MeterInstallationController> logger)
       : base(hierarchyFilterService, notificationPublisher, notificationConfigurations, user, configuration, logger)
        {
            this.logger = logger;
            this.service = hierarchyFilterService;
            this.masterDataConfiguration = masterDataConfiguration;
            this.sysConfiguration = sysConfiguration.Value;
            this.user = user;
            this._mapper = meterInstallationMapper;
        }
        [Route("getAsmHierarchyDefinition")]
        [HttpGet]
        public async Task<response_body> getAsmHierarchyDefinition()
        {
            logger.LogInformation("API hit: getAsmHierarchyDefinition() called at {Time}", DateTime.Now);

            response_body resp = new response_body
            {
                status = System.Net.HttpStatusCode.NotFound,
                message = "No Data Found"
            };

            try
            {
                logger.LogInformation("Step 1: Calling repository -> GetAsmHeirarchyDefinition()");

                var data = await service.GetAsmHeirarchyDefinition();

                logger.LogInformation("Step 2: Repository call successful. Rows fetched = {RowCount}", data?.Rows.Count);

                if (data.Rows.Count > 0)
                {
                    logger.LogInformation("Step 3: Data found, preparing success response.");

                    resp.status = System.Net.HttpStatusCode.OK;
                    resp.message = "";
                    resp.gridData = data;
                }
                else
                {
                    logger.LogWarning("Step 3: No rows found from repository.");
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Error in getAsmHierarchyDefinition() at {Time}. Exception: {Message}",
                    DateTime.Now, ex.Message);

                resp.status = System.Net.HttpStatusCode.BadRequest;
                resp.message = ex.Message;
            }

            logger.LogInformation("API finished: getAsmHierarchyDefinition() with status {Status}", resp.status);

            return resp;
        }

        [Route("getAsmHierarchyDetails/{id}")]
        [HttpGet]
        public async Task<response_body> getAsmHierarchyDetails(int id)
        {
            response_body resp = new response_body();
            resp.status = System.Net.HttpStatusCode.NotFound;
            resp.message = "No Data Found";
            try
            {
                var data = await service.GetAsmHeirarchyDetails(id);
                var dropdowndata = await service.GetAsmHierarchyDropdownData(id);
                if (data.Rows.Count >= 0)
                {
                    resp.status = System.Net.HttpStatusCode.OK;
                    resp.message = "";
                    resp.gridData = data;
                    resp.tabledata = JsonConvert.SerializeObject(dropdowndata).ToString();
                }
            }
            catch (Exception ex)
            {
                resp.status = System.Net.HttpStatusCode.BadRequest;
                resp.message = ex.Message.ToString();
            }
            return resp;
        }
    }
}
