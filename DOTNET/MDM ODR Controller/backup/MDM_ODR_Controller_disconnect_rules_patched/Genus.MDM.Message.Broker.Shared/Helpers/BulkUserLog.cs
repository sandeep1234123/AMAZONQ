using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.Message.Broker.Shared.Helpers
{
    public class BulkUserLog
    {
        public string description { get; set; }
        public string file_id { get; set; }

        public string status { get; set; }
        public string username { get; set; }
        public DateTime created_date { get; set; }
        public DateTime updated_date { get; set; }
        public string request { get; set; }
    }
}
