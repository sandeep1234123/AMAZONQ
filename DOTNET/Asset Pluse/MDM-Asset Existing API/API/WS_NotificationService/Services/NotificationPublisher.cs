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
    public class NotificationPublisher : INotificationPublisher
    {
        private readonly INotificationRepository repository;

        public NotificationPublisher(INotificationRepository repository, ApplicationUser user, IConfiguration configuration)
        {
            this.repository = repository;
        }

        public bool Publish(Notification notification)
        {
            try
            {
                return repository.CreateNotifications(notification) > 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
