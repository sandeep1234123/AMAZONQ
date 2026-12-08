using Dapper;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Genus.IoT.DataPersistence
{
    public sealed class AssetDataStoreContext : DataStoreContext
    {
        private readonly NpgsqlDataSource _dataSource;

        // Tune this based on CPU / DB capacity
        private static readonly SemaphoreSlim _dbSemaphore = new(10);

        public AssetDataStoreContext(string connectionString)
        {
            _dataSource = NpgsqlDataSource.Create(connectionString);
        }

        public async Task<IReadOnlyList<T>> CallFunctionForListAsync<T>(
       string functionName,
       DynamicParameters? parameters = null)
        {
            if (string.IsNullOrWhiteSpace(functionName))
                throw new ArgumentException(nameof(functionName));

            await _dbSemaphore.WaitAsync();
            try
            {
                await using var connection =
                    await _dataSource.OpenConnectionAsync();

                bool hasParams =
                    parameters != null &&
                    //parameters.ParameterNames != null &&
                    parameters.ParameterNames.Any();

                string sql = hasParams
                    ? BuildSql(functionName, parameters!)
                    : $"SELECT * FROM {functionName}();";

                var result = await connection.QueryAsync<T>(
                    sql,
                    parameters,
                    commandTimeout: 300
                );

                return result.AsList();
            }
            finally
            {
                _dbSemaphore.Release();
            }
        }


        private static string BuildSql(
            string functionName,
            DynamicParameters parameters)
        {
            // Minimal allocations
            var sb = new StringBuilder(64);
            sb.Append("SELECT * FROM ")
              .Append(functionName)
              .Append('(');

            bool first = true;
            foreach (var name in parameters.ParameterNames)
            {
                if (!first) sb.Append(", ");
                sb.Append('@').Append(name);
                first = false;
            }

            sb.Append(");");
            return sb.ToString();
        }
    }

}

