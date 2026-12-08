using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class ProjectMeterTypes
    {
        public int Id { get; set; }
        public string PrjctName { get; set; }
        public string MfrName { get; set; }
        public string Phase { get; set; }
        public string Wire { get; set; }
        //public string CurrRtg { get; set; }
        public string CurrRtgMin { get; set; }
        public string CurrRtgMax { get; set; }
        public int Qty { get; set; }
        public string CTWC { get; set; }
        public string CtRatio { get; set; }
        public string PtRatio { get; set; }
        public string VltgRtg { get; set; }
        public DateTime CreatedDate { get; set; }
        
    }
}
