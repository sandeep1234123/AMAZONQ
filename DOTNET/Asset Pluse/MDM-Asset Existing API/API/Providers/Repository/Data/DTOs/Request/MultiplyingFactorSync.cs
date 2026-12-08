using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class MultiplyingFactorSync
    {
#nullable enable
        public string? AccountNo { get; set; }          
        public string? MeterNumber { get; set; }        
        public string? MeterCtRatio { get; set; }       
        public string? MeterPtRatio { get; set; }       
        public string? LineCtRatio { get; set; }        
        public string? LinePtRatio { get; set; }        
        public string? MultiplyingFactor { get; set; }  
        public string? TransactionId { get; set; }      

        public string? Status { get; set; } = "RECEIVED";
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string? UpdateBy { get; set; }
#nullable restore
    }


}
