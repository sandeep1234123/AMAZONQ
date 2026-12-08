using System;

namespace Providers.Repository.Data.DTOs.DB
{

    public class MoveOut
    {
        public int Id { get; set; }
        public string ConsumNo { get; set; }
        public string MtrNo { get; set; }
        public string InstlnType { get; set; }
        public DateTime InstlnDate { get; set; }
        public string InstlnBy { get; set; }
        public string InstlnAdds { get; set; }
        public string InstlnRMKS { get; set; }
        public string InitialRdngkWH { get; set; }
        public string InitialRdngkVAH { get; set; }
        public string SnctndLoad { get; set; }
        public string TrffCtgry { get; set; }
        public int IsPrePaid { get; set; }
        public string IntactSealNo { get; set; }
        public string SpareSealNo { get; set; }
        public string UploadPhoto { get; set; }
        public string UploadVideo { get; set; }
        public string OldMtrNO { get; set; }
        public DateTime LastRdngDate { get; set; }
        public string LastRdngValueKWH { get; set; }
        public string LastRdngValueKVAH { get; set; }
        public string MoveOutReason { get; set; }
        public string MoveOutUploadPhoto { get; set; }
        public string MoveOutOldUploadVideo { get; set; }
        public string MoveOutBy { get; set; }
        public string MoveOutRMKS { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }


    }
}
