using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace BusinessIntelligence
{
    public class NotificationService : BaseApplicationService, INotificationService
    {
        private readonly INotificationSubscriber subscriber;

        public NotificationService(INotificationSubscriber subscriber, ApplicationUser user, IConfiguration configuration)
            : base(user, configuration)
        {
            this.subscriber = subscriber;
        }

        protected override DataTable GetDesiredRecords(RangeRequest rangeRequest, bool isCountRequired)
        {
            return subscriber.Get(rangeRequest, isCountRequired, Context.TenantID, Context.UserID, Context.IsDebuggingEnabled);
        }

        public void ModifyUserSubscriptions(List<UserSubscriptions> request)
        {
            subscriber.ModifyUserSubscriptions(Context.UserID, request);
        }

        public DataTable GetUserSubscriptions()
        {
            return subscriber.GetUserSubscriptions(Context.UserID);
        }
    }
}
