using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response
{
    public class CommunicationLog
    {
        public int Id { get; set; }
        public string ChangeType { get; set; }
        public string AppId { get; set; }
        public string RequestPayload { get; set; }
        public string ResponsePayload { get; set; }
        public bool SyncRequired { get; set; }
        public int SyncAttempts { get; set; }
        public DateTime? LastSync_date { get; set; }
        public string Status { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    public class NscIsEdit
    {
        public string AttributeName { get; set; }
        public bool IsEdit { get; set; }
    }
}
