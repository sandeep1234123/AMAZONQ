using System;

namespace Providers.Repository.Data.DTOs.Request
{
    public class SapDbConfiguration
    {
        public string ConfigKey { get; set; }
        public string Url { get; set; }
        public string RequestType { get; set; }
        public int TimeOutInSecs { get; set; }
        public int RetryCount { get; set; }
        public int RetryDelayInSecs { get; set; }
        public string VendorCode { get; set; }
        public int OverrunProtectionInMins { get; set; }
    }

}