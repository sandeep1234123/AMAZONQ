using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class ChangeLog
    {
        public int Id { get; set; }
        public string PayloadId { get; set; }
        public string EntityId { get; set; }
        public string ChangeType { get; set; }
        public string Operation { get; set; }
        public string OldCode { get; set; }
        public string OldName { get; set; }
        public string NewCode { get; set; }
        public string NewName { get; set; }
        public string FullPayload { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string StatusRemarks { get; set; }   // Success / Failed / etc
        public bool IsActive { get; set; }
        public string PayloadNextId { get; set; }
        public long? TotalCount { get; set; }
        public long? SuccessCount { get; set; }
        public long? FailedCount { get; set; }
    }
}
