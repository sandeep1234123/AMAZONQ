using System;

namespace Genus.IoT.Essentials.Integration
{
    public class ExternalRequestContext
    {
        public string ExternalRequestID { get; set; }
        public string TrackingID { get; set; } 
        public string SourceID { get; set; } 
        public DateTime MeterRtc { get; set; } 
        public DateTime ReceiveTimestamp { get; set; } 
        public DateTime? NotificationDateTime { get; set; }
        public string DeviceDataFileName { get; set; }
    }

}
