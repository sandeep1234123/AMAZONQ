using System;

namespace BusinessIntelligence.SPM.Data.Response
{
    public class OperationResult
    {
        #nullable enable
        public string? ConsumerNo { get; set; } //AccountID
        public string? MeterNo { get; set; }
        public string? RequestId { get; set; }
        public string? Status { get; set; }
        #nullable restore
    }
}
