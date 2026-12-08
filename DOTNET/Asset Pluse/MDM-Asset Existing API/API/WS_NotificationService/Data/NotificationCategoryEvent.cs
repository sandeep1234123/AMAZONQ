using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace WS_NotificationService.Data
{
    public class NotificationCategoryEvent
    {
        public string Category { get; set; }
        public string CategoryEvent { get; set; }
        public DateTime CreatedDate { get; set; }
    }
}
