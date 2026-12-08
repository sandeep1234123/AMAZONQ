using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using WS_NotificationService.Interfaces;
using WS_NotificationService.Data;
using Microsoft.Extensions.Configuration;

namespace WS_NotificationService.Services
{
    public class NotificationSubscriber : INotificationSubscriber
    {
        private readonly INotificationRepository repository;

        public NotificationSubscriber(INotificationRepository repository, ApplicationUser user, IConfiguration configuration)
        {
            this.repository = repository;
        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            return repository.Get(rangeRequest, isCountRequired, tenantID, userID, isDebuggingEnabled);
        }

        public void ModifyUserSubscriptions(int userId, List<UserSubscriptions> request)
        {
            repository.ModifyUserSubscriptions(userId, request);
        }

        public DataTable GetUserSubscriptions(int userId)
        {
            return repository.GetUserSubscriptions(userId);
        }
    }
}
