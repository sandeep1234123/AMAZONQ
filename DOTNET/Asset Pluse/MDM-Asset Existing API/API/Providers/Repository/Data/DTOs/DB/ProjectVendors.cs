using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class ProjectVendors
    {
        public int Id { get; set; }
        public string PrjctName { get; set; }
        public string CmpnyName { get; set; }
        public string WrkType { get; set; }
        public string CntctPrsn { get; set; }
         public string CntctDtl { get; set; }
        public string EmailId { get; set; }
        public string Adds { get; set; }
        public DateTime CreatedDate { get; set; }
        
    }
}
