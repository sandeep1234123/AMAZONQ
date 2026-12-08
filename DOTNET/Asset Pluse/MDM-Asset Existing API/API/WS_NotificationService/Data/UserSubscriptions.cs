using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WS_NotificationService.Data
{
    public class UserSubscriptions
    {
        public string Category { get; set; }
        public string CategoryEvent { get; set; }
        public DateTime IsAppSubsc { get; set; }
        public DateTime AppNotifSendTillDate { get; set; }
        public DateTime IsEmailSubsc { get; set; }
        public DateTime EmailNotifSendTillDate { get; set; }
        public DateTime IsTextSubsc { get; set; }
        public DateTime TextNotifSendTillDate { get; set; }
    }
}
