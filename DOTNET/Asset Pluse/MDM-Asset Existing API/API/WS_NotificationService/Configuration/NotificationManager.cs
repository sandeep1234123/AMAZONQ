using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WS_NotificationService.Configuration
{
    public class NotificationManager
    {
        public event EventHandler<NotificationEventArgs> CreateNotification;
        public event EventHandler<NotificationEventArgs> VendorCreated;
        public event EventHandler<NotificationEventArgs> VendorUpdated;

        public void CreateNotificationEvent(object eventData)
        {
            CreateNotification?.Invoke(this, new NotificationEventArgs { EventName = "VendorCreated", EventData = eventData });
        }

        public void OnVendorCreated(object eventData)
        {
            VendorCreated?.Invoke(this, new NotificationEventArgs { EventName = "VendorCreated", EventData = eventData });
        }

        public void OnVendorUpdated(object eventData)
        {
            VendorUpdated?.Invoke(this, new NotificationEventArgs { EventName = "VendorUpdated", EventData = eventData });
        }
    }
}
