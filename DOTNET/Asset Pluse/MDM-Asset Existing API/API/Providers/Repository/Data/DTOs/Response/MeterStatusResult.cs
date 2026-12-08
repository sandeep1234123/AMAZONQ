using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Response
{
    public class MeterStatusResult
    {
        public string MeterStatus { get; set; }
        public int? MeterConditionId { get; set; }
        public string CreatedBy { get; set; }
    }
}
