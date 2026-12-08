using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace WS_NotificationService.Configuration
{
    public class NotificationListener
    {
        private readonly INotificationRepository repository;
        private readonly ILogger<NotificationListener> logger;
        public NotificationListener(NotificationManager notificationManager, INotificationRepository repository, ILogger<NotificationListener> logger)
        {
            notificationManager.CreateNotification += CreatedNotificationHandler;
            notificationManager.VendorCreated += VendorCreatedHandler;
            notificationManager.VendorUpdated += VendorUpdatedHandler;
            this.repository = repository;
            this.logger = logger;
        }

        private void CreatedNotificationHandler(object sender, NotificationEventArgs e)
        {
            logger.LogInformation("dfdsfdsfdsfdsfdsfds", "dfdsfsdfdsfsdfsd");
            //repository.CreateNotifications(new Notification { Attributes = "dfgdfgdfg", Category = "fdgfdg", CategoryEvent = "dfgfdgfdg", CreatedDate = new DateTime() });
        }

        private void VendorCreatedHandler(object sender, NotificationEventArgs e)
        {
            logger.LogInformation("dfdsfdsfdsfdsfdsfds", "dfdsfsdfdsfsdfsd");
            //repository.CreateNotifications(new Notification { Attributes = "dfgdfgdfg", Category = "fdgfdg" , CategoryEvent = "dfgfdgfdg", CreatedDate = new DateTime() });
        }

        private void VendorUpdatedHandler(object sender, NotificationEventArgs e)
        {
            // Generate and send notifications for vendor update
        }
    }
}
