using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class MeterSeals
    {
        public int Id { get; set; }
        public string MtrNo { get; set; }
        public string SealNo { get; set; }
        public string SealType { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
    }
}
