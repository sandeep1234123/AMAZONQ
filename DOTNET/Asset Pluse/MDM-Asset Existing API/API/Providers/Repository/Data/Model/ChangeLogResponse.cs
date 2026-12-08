using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.Model
{
    public class ChangeLogResponse
    {
        public string ChangeType { get; set; } // OfficeHierarchy or NetworkHierarchy
        public string Operation { get; set; } // New or Update
        public bool IsActive { get; set; } // Insert / Update structure / Update name
        public string StatusRemarks { get; set; } // Success / No Change / Failed
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
    public class ChangeLogResponseModel
    {
        public string Id { get; set; } // unique id
        public string Payload { get; set; } // Payload
        public string ChangeType { get; set; } // OfficeHierarchy or NetworkHierarchy
        public string Operation { get; set; } // New or Update
        public bool IsActive { get; set; } // Insert / Update structure / Update name
        public string StatusRemarks { get; set; } // Success / No Change / Failed
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
