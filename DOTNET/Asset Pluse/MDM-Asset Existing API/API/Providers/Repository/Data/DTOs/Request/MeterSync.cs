using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
namespace Providers.Repository.Data.DTOs.Request
{
    public class MeterSync
    {
        public string ConsumerNumber { get; set; }
        public string MeterNumber { get; set; }
        public DateTime SyncDate { get; set; }
        public string Remarks { get; set; }
    }
}
