namespace Providers.Repository.Data.DTOs.Response
{
    public class MeterInstallationStatusResult
    {
        public string MdmStatus { get; set; }
        public string MdmToUbsRmsStatus { get; set; }
        public string UbsRmsStatus { get; set; }
        public string MdmKnoStatus { get; set; }
    }
}
