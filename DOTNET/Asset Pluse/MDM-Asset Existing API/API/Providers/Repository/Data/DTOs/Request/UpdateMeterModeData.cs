using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class UpdateMeterModeData
    {
        #nullable enable
        public string? RequestId { get; set; }
        public string? Attribute { get; set; }
        #nullable restore
        public string ConsumerNumber { get; set; }
        #nullable enable
        public string? ChangeValue { get; set; }
        public string? MeterNumber { get; set; }
        public string? DTCode { get; set; }
        public string? FeederCode { get; set; }
        public string? Code { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime? UpdateDate { get; set; }
        public string? UpdateBy { get; set; }
        public string? Param1 { get; set; }

    }
}
