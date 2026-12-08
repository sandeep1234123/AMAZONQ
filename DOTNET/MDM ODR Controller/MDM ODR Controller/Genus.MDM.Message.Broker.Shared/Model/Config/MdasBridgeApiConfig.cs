namespace Genus.MDM.Message.Broker.Shared.Model.Config
{
    public class MdasBridgeApiConfig
    {
        public string ServerUrl { get; set; }
        public string RFServerUrl { get; set; }
        //public string MeterJobEndPoint { get; set; }
        //public string MeterTouJobEndPoint { get; set; }
        //public string CheckJobStatusEndPoint { get; set; }
        public string CallBackUrlForMDAS { get; set; }
        public string CallBackUrlForMDASInspect { get; set; }
        public AuthenticationConfig Authentication { get; set; }
        public string CheckRCDCJobStatusUrl { get; set; }
    }

    public class AuthenticationConfig
    {
        public bool IsRequired { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
    }

}
