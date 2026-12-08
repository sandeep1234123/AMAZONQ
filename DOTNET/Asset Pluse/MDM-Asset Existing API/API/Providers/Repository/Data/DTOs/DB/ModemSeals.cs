using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class ModemSeals
    {
        public int Id { get; set; }
        public string ModemNumber { get; set; }
        public string SealNo { get; set; }
        public string SealType { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
    }
}
