using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using System.Data;
using WS_NotificationService.Data;

namespace WS_NotificationService.Interfaces
{
    public interface INotificationPublisher
    {
        bool Publish(Notification notification);
    }
}