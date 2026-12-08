using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Providers.Repository.Interfaces
{
    public interface IMtrngModeMDM
    {
        DataTable GetMeteringMode(List<string> meterNumbers);

        DataTable GetMDM_DATA(DateOnly fromDate, DateOnly toDate);


    }
}
