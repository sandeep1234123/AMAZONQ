using Npgsql;
using Providers.Common.Data;
using Providers.Repository.Interfaces;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace Providers.Repository
{
    internal class AssetsRepository : IAssetsRepository
    {
        public AssetsRepository()
        {

        }

        public BooleanResponse SaveAssetsData(string query, DataTable parameters)
        {
            var response = new BooleanResponse();
            try
            {
                response.Data = NpgsqlHelper.ExecuteNonQuery(NpgsqlHelper.ConnectionString, CommandType.Text, query, ToNpgsqlParameters(parameters).ToArray()) > 0;
                if (!response.Data)
                {
                    response.Message = ResponseStatus.Failed.ToString();
                    response.Status = ResponseStatus.Failed;
                }
            }
            catch (PostgresException ex)
            {
                response.Message = ResponseStatus.Failed.ToString();
                response.Status = ResponseStatus.Failed;
                response.ErrorDescription = ex.MessageText;
                if (Convert.ToInt16(ex.Code) == ((int)ResponseStatus.Duplicate))
                {
                    response.Message = ResponseStatus.Duplicate.ToString();
                    response.Status = ResponseStatus.Duplicate;
                }
            }
            return response;
        }

        private List<NpgsqlParameter> ToNpgsqlParameters(DataTable parameter)
        {
            List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();
            var columns = parameter.Columns.Cast<DataColumn>();
            foreach (var column in columns)
            {
                var value = parameter.Rows[0][column].ToString();
                parameters.Add(new NpgsqlParameter($"@{column.ColumnName.ToLower()}", string.IsNullOrEmpty(value) ? null : value));
            }

            return parameters;
        }

        public BooleanResponse SaveAssetsData(string query, dynamic parameters)
        {
            var response = new BooleanResponse();
            try
            {
                response.Data = NpgsqlHelper.ExecuteNonQuery(NpgsqlHelper.ConnectionString, CommandType.Text, query, ToNpgsqlParameters(parameters).ToArray()) > 0;
                if (!response.Data)
                {
                    response.Message = ResponseStatus.Failed.ToString();
                    response.Status = ResponseStatus.Failed;
                }
            }
            catch (PostgresException ex)
            {
                response.Message = ResponseStatus.Failed.ToString();
                response.Status = ResponseStatus.Failed;
                response.ErrorDescription = ex.MessageText;
                if (Convert.ToInt16(ex.Code) == ((int)ResponseStatus.Duplicate))
                {
                    response.Message = ResponseStatus.Duplicate.ToString();
                    response.Status = ResponseStatus.Duplicate;
                }
            }
            return response;
        }

        public List<NpgsqlParameter> ToNpgsqlParameters(dynamic request)
        {
            List<NpgsqlParameter> parameters = new List<NpgsqlParameter>();
            foreach (var item in request.GetType().GetProperties())
            {
                parameters.Add(new NpgsqlParameter($"@{Convert.ToString(item.Name).ToLower()}", item.GetValue(request, new object[] { "" })));
            }
            return parameters;
        }
    }
}