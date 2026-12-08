using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Response;
using System;
using System.Text.Json;

namespace Providers.Repository
{
    public class BaseApplicationRepository : BaseRepository
    {
        protected BaseApplicationRepository(DataStoreContext storeContext) : base(storeContext)
        {
        }

        protected string PaginationQuery(string query, string orderByColumnName, string sortOrder, RangeRequest rangeRequest, ParameterCollection parameterCollection)
        {
            if(rangeRequest is not null && rangeRequest.Start.HasValue && rangeRequest.End.HasValue)
            {
                query = base.PaginationQuery(query, orderByColumnName, sortOrder, rangeRequest.End.Value - rangeRequest.Start.Value + 1, rangeRequest.Start.Value - 1, parameterCollection);
            }

            return query;
        }

        protected (bool, string) DeleteRecordByStoreProcedure(string procedure, ParameterCollection parameters)
        {
            bool result = false;
            string errorMessage = null;

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                try
                {
                    DeleteResponse data = JsonSerializer.Deserialize<DeleteResponse>(Convert.ToString(dataLibrary.SQLExecuteStoreProcedure(procedure, parameters, true)));
                    result = data.CanDelete;
                    errorMessage = data.Message;
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                }
            }

            return (result, errorMessage);
        }
    }
}
