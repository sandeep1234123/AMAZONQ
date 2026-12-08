using AutoMapper.Configuration;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Microsoft.Extensions.Configuration;
using Providers;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;

namespace Providers.Repository
{
    public class MtrngModeMDMRepository : BaseApplicationRepository,IMtrngModeMDM
    {
        public MtrngModeMDMRepository(MdmsStoreContext mdmStoreContext) : base(mdmStoreContext)
        {

        }
        public DataTable GetMeteringMode(List<string> meterNumbers)
        {
            if (meterNumbers == null || meterNumbers.Count == 0)
                return null;

            DataTable dataTable;
            string query;
            ParameterCollection parameters = new ParameterCollection();
            if (meterNumbers.Count == 1)
            {
                query = @"SELECT meter_id AS MtrNo, metering_mode
                  FROM master.meters
                  WHERE meter_id = @meter_number";
                var meterNumber = meterNumbers?[0]?.Trim();
                parameters.Add("@meter_number", meterNumber);
            }
            else
            {
                query = $@"SELECT meter_id AS MtrNo, metering_mode
                   FROM master.meters
                   WHERE meter_id IN ({string.Join(",", meterNumbers.Select((x, i) => "@meter_number" + i))})";

                for (int i = 0; i < meterNumbers.Count; i++)
                {
                    parameters.Add("@meter_number" + i, meterNumbers[i]);
                }
            }

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }
            return dataTable;
        }

        public DataTable GetMDM_DATA(DateOnly fromDate, DateOnly toDate)
        {
            DataTable dt = new DataTable();

            string query = "SELECT * FROM public.asset_billingreport_summary(@FromDate, @ToDate);";

            ParameterCollection parameters = new ParameterCollection();

            parameters.Add("@FromDate", fromDate.ToDateTime(TimeOnly.MinValue));
            parameters.Add("@ToDate", toDate.ToDateTime(TimeOnly.MinValue));

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstanceReadOnly())
            {
                dt = dataLibrary.SQLGetDataTable(query, parameters);
            }

            return dt;
        }

    }
}
