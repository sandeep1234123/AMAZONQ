using BusinessIntelligence.Interface;
using Genus.IoT.Essentials.Extensions;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BusinessIntelligence.MyProvider
{
    public class mdmMtrngModeService : ImdmMtrngModeService
    {
        private readonly IMtrngModeMDM _repository;

        public mdmMtrngModeService(IMtrngModeMDM repository)
        {
            _repository = repository;
        }

        public Dictionary<string, string> GetMeteringModeMap(DataTable sourceTable)
        {
            var meterNumbers = sourceTable.AsEnumerable()
                .Select(r => r.ReadString("MeterNumber"))
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();

            var modeTable = _repository.GetMeteringMode(meterNumbers);

            var result = new Dictionary<string, string>();

            if (modeTable?.Rows.Count > 0)
            {
                foreach (DataRow row in modeTable.Rows)
                {
                    result[row.ReadString("MtrNo")] =
                        row.ReadString("metering_mode");
                }
            }

            return result;
        }

        public DataTable GetMDM_DATA(DateOnly fromDate, DateOnly toDate)
        {
            return _repository.GetMDM_DATA(fromDate, toDate);
        }


    }
}
