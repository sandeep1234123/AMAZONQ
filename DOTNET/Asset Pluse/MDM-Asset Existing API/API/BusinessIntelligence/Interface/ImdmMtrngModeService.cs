using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.Interface
{
    public interface ImdmMtrngModeService
    {
        Dictionary<string, string> GetMeteringModeMap(DataTable sourceTable);

        DataTable GetMDM_DATA(DateOnly fromDate, DateOnly toDate);


    }
}
