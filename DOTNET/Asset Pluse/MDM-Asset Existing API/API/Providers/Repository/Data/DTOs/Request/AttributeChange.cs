using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class AttributeChange
    {
        #nullable enable
        public string? RequestId { get; set; }
        public string? Type { get; set; }
        public DateTime? EffectiveDate { get; set; }
        #nullable restore
        public string AccountId { get; set; }
        #nullable enable
        public string? ChangeValue { get; set; }
        public string? MeterNumber { get; set; }
        public string? Param1 { get; set; } //Number of Power Looms - 1.0HP
        public string? Param2 { get; set; }
        public string? Param3 { get; set; }
        public string? Param4 { get; set; }
        public string? Param5 { get; set; }
        public string? Status { get; set; } = "RECEIVED";
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string? UpdateBy { get; set; }
        #nullable restore
    }


}
