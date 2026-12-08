using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class MeterSwapResponseModel
    {
        public string TransactionId { get; set; }
        public string Payload { get; set; } // Payload
        public string OperationType { get; set; } 
        public string StatusRemarks { get; set; } // Success / Saved / Swapped
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
