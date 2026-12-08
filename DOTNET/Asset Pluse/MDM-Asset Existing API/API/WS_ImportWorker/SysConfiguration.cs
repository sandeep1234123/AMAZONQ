using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WS_ImportWorker
{
    public class SysConfiguration
    {
        public string AssetAPIUrl { get; set; }
        public string Environment { get; set; }
        public string UtilityName { get; set; }
        public int ImportServiceProcessTimeMS { get; set; }
    }
}
