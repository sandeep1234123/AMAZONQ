using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using System.Data;
using WS_NotificationService.Data;

namespace WS_NotificationService.Interfaces
{
    public interface INotificationSubscriber
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        void ModifyUserSubscriptions(int userId, List<UserSubscriptions> request);
        DataTable GetUserSubscriptions(int userId);
    }
}