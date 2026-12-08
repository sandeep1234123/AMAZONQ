using Genus.IoT.Essentials.DataStructures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Collections.Generic;
using System.Text.Json;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Web.Views;
using Microsoft.AspNetCore.Authorization;
using Genus.IoT.Essentials.Web;
using BusinessIntelligence;
using WS_NotificationService.Data;

namespace API.Controllers
{
    public class NotificationController : ResourceController
    {
        private readonly INotificationService service;
        private readonly ILogger<NotificationController> logger;

        public NotificationController(INotificationService notificationService, ApplicationUser user, IConfiguration configuration, ILogger<NotificationController> logger)
        : base(notificationService, user, configuration, logger)
        {
            this.logger = logger;
            this.service = notificationService;
        }

        [HttpGet]
        [Route("api/Notification")]
        public IActionResult List([FromQuery] string filter)
        {
            RangeRequest request = this.BuildRangeRequest(filter);
            return base.GetList(request);
        }

        [HttpPost]
        [Route("api/Notification/ModifyUserSubscriptions")]
        public void ModifyUserSubscriptions(List<UserSubscriptions> request)
        {
            service.ModifyUserSubscriptions(request);
        }

        [HttpPost]
        [Route("api/Notification/GetUserSubscriptions")]
        public DataTable GetUserSubscriptions()
        {
            return service.GetUserSubscriptions();
        }

        protected override DataGridPartialView BuildGridPartialView(RangeRequest rangeRequest, DataTable dataTable, GridOption options = null, List<Actions> actions = null)
        {
            return base.BuildGridPartialView(rangeRequest, dataTable, options, actions);
        }

        private RangeRequest BuildRangeRequest(string base64JsonString)
        {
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
                    { "createdDateFrom", System.DateTime.Now.Date.AddDays(-60)},
                    { "createdDateTo", System.DateTime.Now.Date.AddDays(1).AddMinutes(-1)},
                };

                rangeRequest = base.BuildRangeRequest(null, start, end, totalRecords, search, filters);
            }
            else
            {
                rangeRequest = base.BuildRangeRequest(base64JsonString);
                logger.LogDebug(JsonSerializer.Serialize(rangeRequest));
                //ExtractDateFilters(rangeRequest.Filters);
            }

            return rangeRequest;
        }
    }
}
