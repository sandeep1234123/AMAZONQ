using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class Vendor
    {
        public int Id { get; set; }
        public string CmpnyName { get; set; }
        public string WrkType { get; set; }
        public string CntctPrsn { get; set; }
        public string CntctDtl { get; set; }
        public string EmailID { get; set; }
        public string Adds { get; set; }
       // public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
       // public int CreatedBy { get; set; }
       
    }
}