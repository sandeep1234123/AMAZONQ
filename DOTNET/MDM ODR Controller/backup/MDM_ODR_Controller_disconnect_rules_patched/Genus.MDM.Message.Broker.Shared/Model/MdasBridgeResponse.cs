using System.Net;

namespace Genus.Message.Broker.Model
{
    public class MdasBridgeResponse
    {
        public int StatusCode { get; set; }
        public string Message { get; set; }
    }

    public class MdasBridgeRCDCRefreshResponse
    {
        public long refid { get; set; }
        public string meterid { get; set; }
        public string jobid { get; set; }
        public int status { get; set; }
        public string actiondatetime { get; set; }
        public string jobname { get; set; }
        public string action { get; set; }
        public string clientid { get; set; }
        public string jobdata { get; set; }
    }


}
