using Genus.IoT.Essentials.DataStructures;
using System.Collections.Generic;
using System.Data;
using WS_NotificationService.Data;

namespace WS_NotificationService.Interfaces
{
    public interface INotificationRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        int CreateNotifications(Notification request);
        void ModifyUserSubscriptions(int userId, List<UserSubscriptions> request);
        DataTable GetUserSubscriptions(int userId);
    }
}