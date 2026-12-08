using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WS_NotificationService.Data
{
    public class NotificationsTemplate
    {
        public string Category { get; set; }
        public string CategoryEvent { get; set; }
        public string Language { get; set; }
        public string APPTemplate { get; set; }
        public string EmailTemplate { get; set; }
        public string TextTemplate { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
