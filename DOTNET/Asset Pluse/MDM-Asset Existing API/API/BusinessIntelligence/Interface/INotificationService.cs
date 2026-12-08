using BusinessIntelligence.Interface;
using System.Collections.Generic;
using System.Data;
using WS_NotificationService.Data;

namespace BusinessIntelligence
{
    public interface INotificationService : IBaseApplicationService
    {
        void ModifyUserSubscriptions(List<UserSubscriptions> request);
        DataTable GetUserSubscriptions();
    }
}