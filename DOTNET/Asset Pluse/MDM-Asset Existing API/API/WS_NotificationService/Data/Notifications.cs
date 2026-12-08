using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WS_NotificationService.Data
{
    public class Notification
    {
        public string Category { get; set; }
        public string Title { get; set; }
        public string SubTitle { get; set; }
        public DateTime EventTime { get; set; }
        public string Parameters { get; set; }
    }
}
