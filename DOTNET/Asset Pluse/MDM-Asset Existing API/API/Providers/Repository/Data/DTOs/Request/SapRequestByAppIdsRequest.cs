using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Data.DTOs.Request
{
    public class SapRequestByAppIdsRequest
    {
        public List<string> AppIds { get; set; }
    }
}
