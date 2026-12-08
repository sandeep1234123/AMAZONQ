using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.MDM.RCDC.Scheduler.Model
{
    public  class DataSyncFlag
    {
        public int id { get; set; }
        public string client_id { get; set; }
        public string file_processing_key { get; set; }
        public DateTime? last_processed_date { get; set; }
        public int attempt_count { get; set; }
        public string profilename { get; set; }


    }
}
