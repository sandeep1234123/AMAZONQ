using Dapper;
using DocumentFormat.OpenXml.InkML;
using DocumentFormat.OpenXml.Office2010.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Npgsql;
using Providers;
using Providers.Common.DTO;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Providers.Repository
{
    public class OnMRepository : BaseApplicationRepository, IOnMRepository
    {
        public OnMRepository(AssetStoreContext assetStoreContext) : base(assetStoreContext)
        {

        }



        public async Task<object> ProcessPartialOnMAsync(JsonElement request, CancellationToken cancellationToken)
        {
            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                //var options = new JsonSerializerOptions
                //{
                //    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                //    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
                //    WriteIndented = true,

                //};
                //options.Converters.Add(new InstallationTypeConverter());
                //var jsonRequest = JsonSerializer.Serialize(request, options);
                var param = new ParameterCollection();
                param.Add("@p_request", request);
                return await dataLibrary.ExecuteScalarWithoutTransactionAsync("select public.process_onm_cases(@p_request::jsonb)", param);

            }
        }
    }
}
