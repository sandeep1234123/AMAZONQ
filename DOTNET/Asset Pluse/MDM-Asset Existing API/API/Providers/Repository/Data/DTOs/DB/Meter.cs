using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class Meter
    {
        public int Id { get; set; }
        public string MtrNo { get; set; }
        public string PrjctName { get; set; }
        public string MfrName { get; set; }
        public int CommsMode { get; set; }
        public string Phase { get; set; }
        public string Wire { get; set; }
        public string Class { get; set; }
        public string MtrConst { get; set; }
        public string CurrRtgMin { get; set; }
        public string CurrRtgMax { get; set; }
        public string VltgRtg { get; set; }
        public string MtrngMode { get; set; }
        public int CTWC { get; set; }
        public int CtRatio { get; set; }
        public int PtRatio { get; set; }
        public string FwVer { get; set; }
        public string NicFwVer { get; set; }
        public string NicHwVer { get; set; }
        public string CommsModId { get; set; }
        public string SimId { get; set; }
        public string MtrIPAdds { get; set; }
        public int DgtlDigit { get; set; }
        public DateTime DsptchDate { get; set; }
        public DateTime DlvryChlnDate { get; set; }
        public DateTime RcvdDate { get; set; }
        public string NicSrlNo { get; set; }
        public string MltplctnFctr { get; set; }
        public string PymntMode { get; set; }
        public int PrdctnYr { get; set; }
        public int PrdctnMnth { get; set; }
        public string DsptchInstrctnNo { get; set; }
        public string DlvryChlnNo { get; set; }
        public string InspctnRpt { get; set; }
        public string MtrFileId { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
        public bool IsActive { get; set; }
    }
}
