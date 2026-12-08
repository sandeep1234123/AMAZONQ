using System;
using System.Collections.Generic;

namespace Genus.IoT.Essentials.DataStructures
{
    public class RequestContext
    {
        public string TransactionUniqueID { get; set; }
        public DateTime TransactionTimestamp { get; set; }
        public string Supply { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
        public DeviceSelection DeviceSelection { get; set; }
        public RequestSchedule Schedule { get; set; }
        public RequestContext()
        {
            Schedule = new RequestSchedule();
        }
    }
}
