using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface ISwappingMeterService   : IBaseApplicationService
    {
        DataTable GetSwappingMeterList(string value, int pageNo, int pageSize);
        DataTable GetOperationList();
    }
}
