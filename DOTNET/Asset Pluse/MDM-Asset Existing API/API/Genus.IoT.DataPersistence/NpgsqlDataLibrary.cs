using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using Npgsql;
using NpgsqlTypes;

namespace Genus.IoT.DataPersistence
{
    public sealed partial class DataLibraryHelper : IDisposable
    {
        string connectionString = null;
        public DataLibraryHelper(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public object SQLExecuteNonQuery(string command, ParameterCollection parameterList, bool returnIdentity = false, [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            NpgsqlCommand sqlCommand = new NpgsqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            return ExecuteNonQuery(sqlCommand, parameterList, returnIdentity,
                memberName: memberName, sourceFilePath: sourceFilePath, sourceLineNumber: sourceLineNumber);
        }
        public object SQLExecuteStoreProcedure(string procedureName, ParameterCollection parameterList,
            bool isOperationStatusRequired = false,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            NpgsqlCommand sqlCommand = new NpgsqlCommand();
            NpgsqlParameter sqlParameter = new NpgsqlParameter();
            object returnValue = null;
            try
            {
                sqlCommand.Connection = ActiveConnection(this.connectionString);

                sqlCommand.Parameters.Clear();
                StringBuilder parameters = new StringBuilder();

                if (parameterList?.Parameters.Count > 0)
                {
                    foreach (DictionaryEntry parameter in parameterList.Parameters)
                    {
                        parameters.Append($"{parameter.Key.ToString().Substring(1)}:={parameter.Key},");
                        var mappedType = GetMappedType(parameter.Value.GetType());

                        sqlParameter = sqlCommand.Parameters.AddWithValue(parameter.Key.ToString(), mappedType.dbType, mappedType.size, parameter.Value);
                        sqlParameter.Direction = ParameterDirection.Input;
                    }
                }

                if (isOperationStatusRequired)
                {
                    sqlCommand.Parameters.AddWithValue("@OperationStatus", NpgsqlDbType.Varchar, "InOut");
                    sqlCommand.Parameters["@OperationStatus"].Direction = ParameterDirection.InputOutput;
                    parameters.Append($"OperationStatus:=@OperationStatus,");
                }

                if (parameters.Length > 1)
                {
                    parameters.Length = parameters.Length - 1;
                }

                sqlCommand.CommandText = $"CALL {procedureName}({parameters})".ToLower();
                sqlCommand.ExecuteScalar();

                if (isOperationStatusRequired)
                {
                    returnValue = sqlCommand.Parameters["@OperationStatus"].Value;
                }
                else if (returnValue is null)
                {
                    returnValue = 1;
                }
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                    sourceFilePath, sourceLineNumber, $"SP: {procedureName}", parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }

            return returnValue;
        }
        public int SQLBulkCopy(DataTable dataTable, string destinationTableName,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            int returnValue = 0;
            NpgsqlCommand sqlCommand = new NpgsqlCommand();
            sqlCommand.Connection = ActiveConnection(this.connectionString);

            try
            {
                string columnName = string.Empty;
                string columnValue = string.Empty;
                foreach (DataColumn col in dataTable.Columns)
                {
                    string name = col.ColumnName;
                    columnName += ", " + name;
                    columnValue += ", @" + name;

                    var mappedType = GetMappedType(col.DataType);
                    sqlCommand.Parameters.Add(new NpgsqlParameter("@" + name, mappedType.dbType, mappedType.size, name));
                }
                string query = $"INSERT INTO {dataTable.TableName} ({columnName.Substring(1)}) VALUES ({columnValue.Substring(1)})";

                sqlCommand.CommandText = query;

                NpgsqlDataAdapter sqlDataAdapter = new NpgsqlDataAdapter("SELECT * FROM METERS", sqlCommand.Connection);

                sqlDataAdapter.InsertCommand = sqlCommand;
                sqlDataAdapter.Update(dataTable);

                returnValue = 1;
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, $"Bulk Copy: {dataTable.TableName}", null);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }

            return returnValue;
        }
        public void InsertDataTableRowByRow(DataTable dataTable, string destinationTableName,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            NpgsqlCommand sqlCommand = new NpgsqlCommand();
            sqlCommand.Connection = ActiveConnection(this.connectionString);

            try
            {
                string columnName = string.Empty;
                string columnValue = string.Empty;
                foreach (DataColumn col in dataTable.Columns)
                {
                    string name = col.ColumnName;
                    columnName += ", " + name;
                    columnValue += ", @" + name;
                    Type type = col.DataType;
                    if (col.ExtendedProperties.ContainsKey("DataType"))
                    {
                        type = (Type)col.ExtendedProperties["DataType"];
                    }
                    var mappedType = GetMappedType(type);

                    sqlCommand.Parameters.Add(new NpgsqlParameter("@" + name, mappedType.dbType, mappedType.size, name));
                }
                string query = $"INSERT INTO {dataTable.TableName} ({columnName.Substring(1)}) VALUES ({columnValue.Substring(1)})";

                sqlCommand.CommandText = query;

                NpgsqlDataAdapter sqlDataAdapter = new NpgsqlDataAdapter("SELECT * FROM METERS", sqlCommand.Connection);
                sqlDataAdapter.UpdateBatchSize = 1;
                sqlDataAdapter.InsertCommand = sqlCommand;

                dataTable.Columns.Add("OperationStatus", typeof(Int32));
                foreach (DataRow item in dataTable.Rows)
                {
                    int operationStatus = 1;
                    try
                    {
                        sqlDataAdapter.Update(new DataRow[] { item });
                    }
                    catch (Npgsql.PostgresException ex)
                    {
                        if (ex.MessageText.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
                        {
                            operationStatus = 2;
                        }
                        else
                        {
                            operationStatus = 3;
                        }
                    }
                    catch (Exception ex)
                    {
                        operationStatus = 3;
                    }
                    finally
                    {
                        item["OperationStatus"] = operationStatus;
                    }
                }
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, $"Insert DataTable RowByRow: {dataTable.TableName}", null);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }
        }
        public void InsertUpdateDeleteDataTableRowByRow(DataTable dataTable, string sqlQuery,
           [CallerMemberName] string memberName = "",
           [CallerFilePath] string sourceFilePath = "",
           [CallerLineNumber] int sourceLineNumber = 0)
        {
            try
            {
                dataTable.Columns.Add("OperationStatus", typeof(Int32));
                foreach (DataRow row in dataTable.Rows)
                {
                    NpgsqlCommand sqlCommand = new NpgsqlCommand();

                    sqlCommand.CommandType = CommandType.Text;
                    sqlCommand.CommandText = sqlQuery;

                    ParameterCollection parameterList = new ParameterCollection();
                    foreach (DataColumn col in dataTable.Columns)
                    {
                        if (col.ColumnName != "OperationStatus")
                        {
                            string columnName = col.ColumnName;
                            parameterList.Add($"@{columnName}", row[columnName]);
                        }
                    }
                    int operationStatus = 1;
                    try
                    {
                        int rowsAffected = (Int32)ExecuteNonQuery(sqlCommand, parameterList, false,
                         memberName: memberName, sourceFilePath: sourceFilePath, sourceLineNumber: sourceLineNumber);
                    }
                    catch (Exception ex)
                    {
                        operationStatus = 2;
                    }

                    row["OperationStatus"] = operationStatus;
                }
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                    sourceFilePath, sourceLineNumber, $"Insert-Update-Delete DataTable-RowByRow: {dataTable.TableName}", null);

                throw dataPersistenceException;
            }
        }

        public DataTable SQLGetDataTable(
    string command,
    ParameterCollection parameterList,
    [CallerMemberName] string memberName = "",
    [CallerFilePath] string sourceFilePath = "",
    [CallerLineNumber] int sourceLineNumber = 0)
        {
            DataTable dataTable = new DataTable();

            try
            {
                using (var connection = ActiveConnection(this.connectionString))
                using (var sqlCommand = new NpgsqlCommand(command, connection))
                {
                    sqlCommand.CommandType = CommandType.Text;
                    sqlCommand.CommandTimeout = 300; // ✅ prevent timeout issues

                    // 🔹 Add parameters safely
                    if (parameterList?.Parameters.Count > 0)
                    {
                        foreach (DictionaryEntry parameter in parameterList.Parameters)
                        {
                            string paramName = parameter.Key.ToString();
                            object value = parameter.Value ?? DBNull.Value;

                            NpgsqlParameter npgsqlParam;

                            switch (value)
                            {
                                case DateTime dt:
                                    npgsqlParam = new NpgsqlParameter(paramName, NpgsqlTypes.NpgsqlDbType.Date)
                                    {
                                        Value = dt
                                    };
                                    break;

                                case int i:
                                    npgsqlParam = new NpgsqlParameter(paramName, NpgsqlTypes.NpgsqlDbType.Integer)
                                    {
                                        Value = i
                                    };
                                    break;

                                case long l:
                                    npgsqlParam = new NpgsqlParameter(paramName, NpgsqlTypes.NpgsqlDbType.Bigint)
                                    {
                                        Value = l
                                    };
                                    break;

                                case decimal d:
                                    npgsqlParam = new NpgsqlParameter(paramName, NpgsqlTypes.NpgsqlDbType.Numeric)
                                    {
                                        Value = d
                                    };
                                    break;

                                case bool b:
                                    npgsqlParam = new NpgsqlParameter(paramName, NpgsqlTypes.NpgsqlDbType.Boolean)
                                    {
                                        Value = b
                                    };
                                    break;

                                default:
                                    npgsqlParam = new NpgsqlParameter(paramName, value);
                                    break;
                            }

                            sqlCommand.Parameters.Add(npgsqlParam);
                        }
                    }

                    // 🔹 Execute safely using reader
                    using (var reader = sqlCommand.ExecuteReader())
                    {
                        dataTable.Load(reader); // ✅ best practice
                    }
                }
            }
            catch (Exception exception)
            {
                throw DataPersistenceException.GetInstance(
                    exception,
                    memberName,
                    sourceFilePath,
                    sourceLineNumber,
                    command,
                    parameterList?.Parameters);
            }

            return dataTable;
        }
        public DataTable SQL_GetDataTable(string query, ParameterCollection parameterList,
            DataTable dataTable = null,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            DataTable sqlDataTable = null;
            if (dataTable == null)
            {
                sqlDataTable = new DataTable();
            }
            else
            {
                sqlDataTable = dataTable;
            }

            query = query.Replace("]", "\"").Replace("[", "\"");

            NpgsqlDataAdapter sqlAdapter = null;
            NpgsqlParameter sqlParameter = new NpgsqlParameter();
            NpgsqlCommand sqlCommand = new NpgsqlCommand();

            try
            {
                sqlCommand.CommandType = CommandType.Text;
                sqlCommand.Parameters.Clear();
                sqlAdapter = new NpgsqlDataAdapter(query, this.connectionString);

                if (parameterList?.Parameters.Count > 0)
                {
                    foreach (DictionaryEntry parameter in parameterList.Parameters)
                    {
                        sqlAdapter.SelectCommand.Parameters.AddWithValue(parameter.Key.ToString(), parameter.Value);
                    }
                }

                sqlAdapter.Fill(sqlDataTable);
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, query, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }

            return sqlDataTable;
        }
        public int UpdateDataTableFirstRow(DataTable dataTable, string primaryKey,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            StringBuilder updateStatement = new StringBuilder();
            ParameterCollection parameters = new ParameterCollection();

            DataRow row = dataTable.Rows[0];
            foreach (DataColumn column in dataTable.Columns)
            {
                string columnName = column.ColumnName;

                parameters.Add($"@{columnName}", row[columnName]);

                if (!columnName.Equals(primaryKey, StringComparison.InvariantCultureIgnoreCase))
                {
                    updateStatement.Append($"{columnName}=@{columnName},");
                }
            }

            updateStatement.Length = updateStatement.Length - 1;

            string sqlQuery = $"Update {dataTable.TableName} SET {updateStatement} " +
                $" WHERE {primaryKey} = @{primaryKey}";

            int rowsAffected = (Int32)SQLExecuteNonQuery(sqlQuery, parameters,
                memberName: memberName, sourceFilePath: sourceFilePath, sourceLineNumber: sourceLineNumber);

            return rowsAffected;
        }
        public int UpdateDataTableRowByRow(DataTable dataTable, string primaryKey,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            int rowsAffected = 0;
            NpgsqlCommand sqlCommand = new NpgsqlCommand();
            sqlCommand.Connection = ActiveConnection(this.connectionString);

            StringBuilder updateStatement = new StringBuilder();
            ParameterCollection parameters = new ParameterCollection();

            try
            {
                DataRow row = dataTable.Rows[0];
                foreach (DataColumn column in dataTable.Columns)
                {
                    string columnName = column.ColumnName;

                    parameters.Add($"@{columnName}", row[columnName]);

                    if (!columnName.Equals(primaryKey, StringComparison.InvariantCultureIgnoreCase))
                    {
                        updateStatement.Append($"{columnName}=@{columnName},");
                    }

                    var mappedType = GetMappedType(column.DataType);
                    sqlCommand.Parameters.Add(new NpgsqlParameter("@" + columnName, mappedType.dbType, mappedType.size, columnName));

                }
                updateStatement.Length = updateStatement.Length - 1;
                string sqlQuery = $"Update {dataTable.TableName} SET {updateStatement} WHERE {primaryKey} = @{primaryKey}";
                sqlCommand.CommandText = sqlQuery;

                NpgsqlDataAdapter sqlDataAdapter = new NpgsqlDataAdapter("SELECT * FROM METERS", sqlCommand.Connection);
                sqlDataAdapter.UpdateBatchSize = 1;
                sqlDataAdapter.UpdateCommand = sqlCommand;

                dataTable.Columns.Add("OperationStatus", typeof(Int32));
                foreach (DataRow item in dataTable.Rows)
                {
                    int operationStatus = 1;
                    try
                    {
                        item.AcceptChanges();
                        item.SetModified();
                        sqlDataAdapter.Update(new DataRow[] { item });

                        rowsAffected += 1;
                    }
                    catch (Npgsql.PostgresException ex)
                    {
                        if (ex.MessageText.Contains("duplicate key", StringComparison.OrdinalIgnoreCase))
                        {
                            operationStatus = 2;
                        }
                        else
                        {
                            operationStatus = 3;
                        }
                    }
                    catch (Exception ex)
                    {
                        operationStatus = 3;
                    }
                    finally
                    {
                        item["OperationStatus"] = operationStatus;
                    }
                }

            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, $"Update DataTable RowByRow: {dataTable.TableName}", null);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }

            return rowsAffected;
        }
        public object ExecuteScalar(string command, ParameterCollection parameterList,
          NpgsqlTransaction sqlTransaction = null,
          bool closeConnectionOnError = true,
          string memberName = "", string sourceFilePath = "", int sourceLineNumber = 0)
        {
            NpgsqlCommand sqlCommand = new NpgsqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            object returnValue = null;
            bool errorInExecution = false;

            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new NpgsqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            sqlCommand.Connection = sqlTransaction is null ? ActiveConnection(this.connectionString) : sqlTransaction.Connection;

            sqlCommand.Transaction = sqlTransaction ?? sqlCommand.Connection.BeginTransaction();

            try
            {
                returnValue = sqlCommand.ExecuteScalar();
            }
            catch (Exception exception)
            {
                errorInExecution = true;
                if (sqlTransaction is null)
                {
                    sqlCommand.Transaction.Rollback();
                }

                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, command, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                if ((errorInExecution && closeConnectionOnError) || (sqlTransaction is null && !errorInExecution))
                {
                    CloseConnection(sqlCommand.Connection);
                }
            }

            return returnValue;
        }

        public object ExecuteScalarWithoutTransaction(string command, ParameterCollection parameterList,
         NpgsqlTransaction sqlTransaction = null,
         bool closeConnectionOnError = true,
         string memberName = "", string sourceFilePath = "", int sourceLineNumber = 0)
        {
            NpgsqlCommand sqlCommand = new NpgsqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            object returnValue = null;
            bool errorInExecution = false;

            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new NpgsqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            sqlCommand.Connection = sqlTransaction is null ? ActiveConnection(this.connectionString) : sqlTransaction.Connection;

            //sqlCommand.Transaction = sqlTransaction ?? sqlCommand.Connection.BeginTransaction();

            try
            {
                returnValue = sqlCommand.ExecuteScalar();
            }
            catch (Exception exception)
            {
                errorInExecution = true;
                if (sqlTransaction is null)
                {
                    sqlCommand.Transaction.Rollback();
                }

                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, command, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                if ((errorInExecution && closeConnectionOnError) || (sqlTransaction is null && !errorInExecution))
                {
                    CloseConnection(sqlCommand.Connection);
                }
            }

            return returnValue;
        }
        #region postgresql function  call
        public async Task<T> CallFunctionForFirstOrDefaultAsync<T>(string functionName, object? parameters = null)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(functionName))
                    throw new ArgumentException("Function name must be provided.", nameof(functionName));
                //the NpgsqlConnection is disposed properly even if an exception occurs.
                await using var connection = new NpgsqlConnection(this.connectionString);
                // Open connection if not already open
                if (connection.State != ConnectionState.Open)
                    await connection.OpenAsync();
                if (parameters is DynamicParameters dynamicParams && dynamicParams.ParameterNames.Any())
                {
                    // Prepare SQL query to call a PostgreSQL function
                    var paramList = string.Join(", ", dynamicParams.ParameterNames.Select(p => "@" + p));
                    return await connection.QueryFirstOrDefaultAsync<T>($"SELECT * FROM {functionName}({paramList});", dynamicParams);
                }
                return await connection.QueryFirstOrDefaultAsync<T>($"SELECT * FROM {functionName}();");
            }
            catch (PostgresException pgEx)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {pgEx.Message}", pgEx);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {ex.Message}", ex);
            }
        }

        public async Task<IEnumerable<T>> CallFunctionForListAsync<T>(string functionName, object? parameters = null)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(functionName))
                    throw new ArgumentException("Function name must be provided.", nameof(functionName));
                //the NpgsqlConnection is disposed properly even if an exception occurs.
                await using var connection = new NpgsqlConnection(this.connectionString);
                // Open connection if not already open
                if (connection.State != ConnectionState.Open)
                    await connection.OpenAsync();
                if (parameters is DynamicParameters dynamicParams && dynamicParams.ParameterNames.Any())
                {
                    // Prepare SQL query to call a PostgreSQL function
                    var paramList = string.Join(", ", dynamicParams.ParameterNames.Select(p => "@" + p));
                    return await connection.QueryAsync<T>($"SELECT * FROM {functionName}({paramList});", dynamicParams);
                }
                return await connection.QueryAsync<T>($"SELECT * FROM {functionName}();");
            }
            catch (PostgresException pgEx)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {pgEx.Message}", pgEx);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {ex.Message}", ex);
            }
        }
        public T CallFunctionForFirstOrDefault<T>(string functionName, object? parameters = null)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(functionName))
                    throw new ArgumentException("Function name must be provided.", nameof(functionName));
                //the NpgsqlConnection is disposed properly even if an exception occurs.
                using var connection = new NpgsqlConnection(this.connectionString);
                // Open connection if not already open
                if (connection.State != ConnectionState.Open)
                    connection.Open();
                if (parameters is DynamicParameters dynamicParams && dynamicParams.ParameterNames.Any())
                {
                    // Prepare SQL query to call a PostgreSQL function
                    var paramList = string.Join(", ", dynamicParams.ParameterNames.Select(p => "@" + p));
                    return connection.QueryFirstOrDefault<T>($"SELECT * FROM {functionName}({paramList});", dynamicParams);
                }
                return connection.QueryFirstOrDefault<T>($"SELECT * FROM {functionName}();");
            }
            catch (PostgresException pgEx)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {pgEx.Message}", pgEx);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {ex.Message}", ex);
            }
        }
        public Task<IEnumerable<T>> CallFunctionForList<T>(string functionName, object? parameters = null)
        {
            try
            {

                if (string.IsNullOrWhiteSpace(functionName))
                    throw new ArgumentException("Function name must be provided.", nameof(functionName));
                //the NpgsqlConnection is disposed properly even if an exception occurs.
                using var connection = new NpgsqlConnection(this.connectionString);
                // Open connection if not already open
                if (connection.State != ConnectionState.Open)
                    connection.Open();
                if (parameters is DynamicParameters dynamicParams && dynamicParams.ParameterNames.Any())
                {
                    // Prepare SQL query to call a PostgreSQL function
                    var paramList = string.Join(", ", dynamicParams.ParameterNames.Select(p => "@" + p));
                    return connection.QueryAsync<T>($"SELECT * FROM {functionName}({paramList});", dynamicParams);
                }
                return connection.QueryAsync<T>($"SELECT * FROM {functionName}();");
            }
            catch (PostgresException pgEx)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {pgEx.Message}", pgEx);
            }
            catch (Exception ex)
            {
                throw new Exception($"Error executing PostgreSql function '{functionName}': {ex.Message}", ex);
            }
        }
        #endregion postgresql function  call
        private object ExecuteNonQuery(NpgsqlCommand sqlCommand, ParameterCollection parameterList, bool returnIdentity,
            NpgsqlTransaction sqlTransaction = null,
            bool closeConnectionOnError = true,
            string memberName = "", string sourceFilePath = "", int sourceLineNumber = 0)
        {
            object rowsAffected = null;
            object identity = null;
            bool errorInExecution = false;

            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new NpgsqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            if (returnIdentity)
            {
                sqlCommand.CommandText += "  RETURNING id;";
            }

            sqlCommand.Connection = sqlTransaction is null ? ActiveConnection(this.connectionString) : sqlTransaction.Connection;
            sqlCommand.Transaction = sqlTransaction ?? sqlCommand.Connection.BeginTransaction();

            try
            {
                if (returnIdentity)
                {
                    identity = sqlCommand.ExecuteScalar();
                }
                else
                {
                    rowsAffected = sqlCommand.ExecuteNonQuery();
                }

                if (sqlTransaction is null)
                {
                    sqlCommand.Transaction.Commit();
                }
            }
            catch (Exception exception)
            {
                errorInExecution = true;
                if (sqlTransaction is null)
                {
                    sqlCommand.Transaction.Rollback();
                }

                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                    sourceFilePath, sourceLineNumber, sqlCommand.CommandText, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                if ((errorInExecution && closeConnectionOnError) || (sqlTransaction is null && !errorInExecution))
                {
                    CloseConnection(sqlCommand.Connection);
                }
            }

            return returnIdentity ? identity : rowsAffected;
        }

        #region Async Methods
        public async Task<object> ExecuteScalarWithoutTransactionAsync(string command, ParameterCollection parameterList,
         NpgsqlTransaction sqlTransaction = null,
         bool closeConnectionOnError = true,
         string memberName = "", string sourceFilePath = "", int sourceLineNumber = 0)
        {
            NpgsqlCommand sqlCommand = new NpgsqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            object returnValue = null;
            bool errorInExecution = false;

            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new NpgsqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            sqlCommand.Connection = sqlTransaction is null ? ActiveConnection(this.connectionString) : sqlTransaction.Connection;

            //sqlCommand.Transaction = sqlTransaction ?? sqlCommand.Connection.BeginTransaction();

            try
            {
                returnValue = await sqlCommand.ExecuteScalarAsync();
            }
            catch (Exception exception)
            {
                errorInExecution = true;
                if (sqlTransaction is null && sqlCommand.Transaction != null)
                {
                    sqlCommand.Transaction.Rollback();
                }

                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, command, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                if ((errorInExecution && closeConnectionOnError) || (sqlTransaction is null && !errorInExecution))
                {
                    CloseConnection(sqlCommand.Connection);
                }
            }

            return returnValue;
        }
        public async Task<object> SQLExecuteStoreProcedureAsync(
    string procedureName,
    ParameterCollection parameterList,
    bool isOperationStatusRequired = false,
    [CallerMemberName] string memberName = "",
    [CallerFilePath] string sourceFilePath = "",
    [CallerLineNumber] int sourceLineNumber = 0)
        {
            object returnValue = null;

            try
            {
                await using var connection = ActiveConnection(this.connectionString);
                await using var sqlCommand = new NpgsqlCommand
                {
                    Connection = connection
                };

                sqlCommand.Parameters.Clear();

                // Maintain parameter order
                List<KeyValuePair<string, string>> parameters = new List<KeyValuePair<string, string>>();

                if (parameterList?.Parameters.Count > 0)
                {
                    foreach (DictionaryEntry parameter in parameterList.Parameters)
                    {
                        var key = parameter.Key.ToString().Substring(1);
                        var value = parameter.Value.ToString();
                        parameters.Add(new KeyValuePair<string, string>(key, value));

                        var mappedType = GetMappedType(parameter.Value.GetType());
                        var sqlParameter = sqlCommand.Parameters.AddWithValue(
                            parameter.Key.ToString(),
                            mappedType.dbType,
                            mappedType.size,
                            parameter.Value
                        );
                        sqlParameter.Direction = ParameterDirection.Input;
                    }
                }

                if (isOperationStatusRequired)
                {
                    sqlCommand.Parameters.AddWithValue("@OperationStatus", NpgsqlDbType.Varchar, "InOut")
                              .Direction = ParameterDirection.InputOutput;
                    parameters.Add(new KeyValuePair<string, string>("OperationStatus", "@OperationStatus"));
                }

                // Build parameter string
                StringBuilder parameterStringBuilder = new StringBuilder();
                foreach (var pair in parameters)
                {
                    var key = pair.Key;
                    var value = pair.Value;

                    if (value.GetType() == typeof(string) || value.GetType() == typeof(DateTime))
                        value = $"'{value}'";

                    parameterStringBuilder.Append($"{key}:={value},");
                }

                if (parameterStringBuilder.Length > 1)
                    parameterStringBuilder.Length--; // Remove trailing comma

                sqlCommand.CommandText = $"CALL {procedureName}({parameterStringBuilder})";

                await sqlCommand.ExecuteScalarAsync();

                if (isOperationStatusRequired)
                {
                    returnValue = sqlCommand.Parameters["@OperationStatus"].Value;
                }
                else if (returnValue is null)
                {
                    returnValue = 1;
                }
            }
            catch (Exception ex)
            {
                var dataPersistenceException = DataPersistenceException.GetInstance(
                    ex, memberName, sourceFilePath, sourceLineNumber, $"SP: {procedureName}", parameterList?.Parameters
                );
                throw dataPersistenceException;
            }

            return returnValue;
        }

        public async Task<DataTable> SQLGetDataTableAsync(string command, ParameterCollection parameterList,
             [CallerMemberName] string memberName = "",
             [CallerFilePath] string sourceFilePath = "",
             [CallerLineNumber] int sourceLineNumber = 0)
        {
            DataTable dataTable = new DataTable();
            NpgsqlCommand sqlCommand = new NpgsqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command.Replace("[", "\"").Replace("]", "\"");

            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.AddWithValue(parameter.Key.ToString(), parameter.Value);
                }
            }

            try
            {
                sqlCommand.Connection = ActiveConnection(this.connectionString);

                using (var reader = await sqlCommand.ExecuteReaderAsync())
                {
                    dataTable.Load(reader); // DataTable.Load works fine with async reader
                }
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(
                    exception,
                    memberName,
                    sourceFilePath,
                    sourceLineNumber,
                    command,
                    parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }

            return dataTable;
        }


        public async Task<object> SQLExecuteNonQueryAsync(
        string command,
        ParameterCollection parameterList,
        bool returnIdentity = false,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string sourceFilePath = "",
        [CallerLineNumber] int sourceLineNumber = 0)
        {
            var sqlCommand = new NpgsqlCommand
            {
                CommandType = CommandType.Text,
                CommandText = command
            };

            // Fill parameters
            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new NpgsqlParameter(parameter.Key.ToString(), parameter.Value ?? DBNull.Value));
                }
            }

            return await ExecuteNonQueryAsync(
                sqlCommand,
                parameterList,
                returnIdentity,
                memberName: memberName,
                sourceFilePath: sourceFilePath,
                sourceLineNumber: sourceLineNumber
            );
        }
        public async Task<DataTable> ExecuteReaderAsync(
    string command,
    ParameterCollection parameterList,
    [CallerMemberName] string memberName = "",
    [CallerFilePath] string sourceFilePath = "",
    [CallerLineNumber] int sourceLineNumber = 0)
        {
            var sqlCommand = new NpgsqlCommand
            {
                CommandType = CommandType.Text,
                CommandText = command
            };

            // Fill parameters
            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(
                        new NpgsqlParameter(parameter.Key.ToString(), parameter.Value ?? DBNull.Value));
                }
            }

            return await ExecuteReaderAsync(
                sqlCommand,
                memberName: memberName,
                sourceFilePath: sourceFilePath,
                sourceLineNumber: sourceLineNumber
            );
        }
        private async Task<DataTable> ExecuteReaderAsync(
    NpgsqlCommand command,
    [CallerMemberName] string memberName = "",
    [CallerFilePath] string sourceFilePath = "",
    [CallerLineNumber] int sourceLineNumber = 0)
        {
            DataTable dataTable = new DataTable();

            using (var connection = new NpgsqlConnection(connectionString))
            {
                command.Connection = connection;

                await connection.OpenAsync();

                using (var reader = await command.ExecuteReaderAsync())
                {
                    dataTable.Load(reader);
                }
            }

            return dataTable;
        }
        private async Task<object> ExecuteNonQueryAsync(
            NpgsqlCommand sqlCommand,
            ParameterCollection parameterList,
            bool returnIdentity,
            string memberName,
            string sourceFilePath,
            int sourceLineNumber)
        {
            object rowsAffected = null;
            object identity = null;
            bool errorInExecution = false;

            using (var conn = new NpgsqlConnection(this.connectionString))
            {
                await conn.OpenAsync();
                sqlCommand.Connection = conn;
                sqlCommand.Transaction = await conn.BeginTransactionAsync();

                try
                {
                    if (returnIdentity)
                    {
                        sqlCommand.CommandText += " RETURNING id;";
                        identity = await sqlCommand.ExecuteScalarAsync();
                    }
                    else
                    {
                        rowsAffected = await sqlCommand.ExecuteNonQueryAsync();
                    }

                    await sqlCommand.Transaction.CommitAsync();
                }
                catch (PostgresException pgException)
                {
                    errorInExecution = true;
                    await sqlCommand.Transaction.RollbackAsync();

                    var dataPersistenceException = DataPersistenceException.GetInstance(pgException, memberName,
                        sourceFilePath, sourceLineNumber, sqlCommand.CommandText, parameterList?.Parameters);

                    throw dataPersistenceException;
                }
                catch (Exception exception)
                {
                    errorInExecution = true;
                    await sqlCommand.Transaction.RollbackAsync();

                    var dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                        sourceFilePath, sourceLineNumber, sqlCommand.CommandText, parameterList?.Parameters);

                    throw dataPersistenceException;
                }
                finally
                {
                    if (conn.State != ConnectionState.Closed)
                        await conn.CloseAsync();
                }
            }

            return returnIdentity ? identity : rowsAffected;
        }

        public async Task<object> ExecuteScalarAsync(
    string command,
    ParameterCollection parameterList,
    NpgsqlTransaction sqlTransaction = null,
    bool closeConnectionOnError = true,
    string memberName = "",
    string sourceFilePath = "",
    int sourceLineNumber = 0)
        {
            await using var sqlCommand = new NpgsqlCommand
            {
                CommandType = CommandType.Text,
                CommandText = command
            };

            object returnValue = null;
            bool errorInExecution = false;

            // ? Add parameters if available
            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new NpgsqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            // ? Open connection
            sqlCommand.Connection = sqlTransaction is null
                ? await ActiveConnectionAsync(this.connectionString)
                : sqlTransaction.Connection;

            sqlCommand.Transaction = sqlTransaction ?? await sqlCommand.Connection.BeginTransactionAsync();

            try
            {
                returnValue = await sqlCommand.ExecuteScalarAsync();
            }
            catch (Exception exception)
            {
                errorInExecution = true;

                if (sqlTransaction is null)
                {
                    try
                    {
                        await sqlCommand.Transaction.RollbackAsync();
                    }
                    catch
                    {
                        // rollback failure should not mask original error
                    }
                }

                var dataPersistenceException = DataPersistenceException.GetInstance(
                    exception, memberName, sourceFilePath, sourceLineNumber, command, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                if ((errorInExecution && closeConnectionOnError) || (sqlTransaction is null && !errorInExecution))
                {
                    await CloseConnectionAsync(sqlCommand.Connection);
                }
            }

            return returnValue;
        }

        private async Task<NpgsqlConnection> ActiveConnectionAsync(string connectionString)
        {
            var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            return connection;
        }

        private async Task CloseConnectionAsync(NpgsqlConnection connection)
        {
            if (connection != null && connection.State != ConnectionState.Closed)
                await connection.CloseAsync();
        }

        #endregion Async Methods

        public void Dispose()
        {
        }
        private NpgsqlConnection ActiveConnection(string connectionString)
        {
            NpgsqlConnection oSQLConn = new NpgsqlConnection(connectionString);
            oSQLConn.Open();
            return oSQLConn;
        }
        private void CloseConnection(NpgsqlConnection conn)
        {
            if (conn != null && conn.State != ConnectionState.Closed)
            {
                conn.Close();
            }
        }
        public static string DATEADD(int increment, string expression)
        {
            return $" DATEADD({increment}, {expression}) ";
        }
        public static string DATEADD(int increment)
        {
            return $" DATEADD({increment}, GETDATE()) ";
        }
        public static string DATEPART(string expression)
        {
            return $" EXTRACT(hour from {expression}) ";
        }
        public static string HourDifference(string expressionStartingDate, string expressionEndingDate = "NOW()")
        {
            return $" Cast(EXTRACT(EPOCH FROM {expressionEndingDate}-{expressionStartingDate})/3600 as integer) ";
        }
        public static string DayDifference(string expressionStartingDate, string expressionEndingDate = "NOW()")
        {
            return $" DATE_PART('day', {expressionEndingDate}-{expressionStartingDate}) ";
        }
        public static string SubtractDays(int numberOfDays, string expressionStartingDate = "NOW()")
        {
            return $" Cast({expressionStartingDate} - INTERVAL '{numberOfDays} DAY' AS DATE)  ";
        }
        public static bool GetBoolValue(bool expressionValue)
        {
            return expressionValue;
        }
        public static string CaseInsensitiveLike()
        {
            return "ILike";
        }
        public static string SecondsDifference(string expressionStartingDate, string expressionEndingDate = "NOW()")
        {
            return $" Cast(EXTRACT(EPOCH FROM date_trunc('second', {expressionEndingDate})-date_trunc('second', {expressionStartingDate})) as integer) ";
        }
        public static string GetDateTimeWithoutSeconds(string expressionDate = "NOW()")
        {
            return $" date_trunc('minute', {expressionDate}) ";
        }
        public static string GetDatePart(string expressionDate)
        {
            return $" {expressionDate}::date ";
        }
        public static string GetMonthYearPart(string expressionDate)
        {
            return $" date_trunc('month', {expressionDate}) ";
        }
        public static string GreatestOfThree(string column1, string column2, string column3)
        {
            return $" GREATEST(MAX({column1}), MAX({column2}),MAX({column3}))";
        }
        private (NpgsqlDbType dbType, int size) GetMappedType(Type type)
        {
            NpgsqlDbType sqlDbType = NpgsqlDbType.Varchar;
            int length = 50000;
            switch (type)
            {
                case Type _ when type == typeof(string):
                    {
                        sqlDbType = NpgsqlDbType.Varchar;
                        break;
                    }
                case Type _ when type == typeof(DateTime):
                    {
                        sqlDbType = NpgsqlDbType.Timestamp;
                        break;
                    }
                case Type _ when type == typeof(decimal):
                case Type _ when type == typeof(double):
                    {
                        sqlDbType = NpgsqlDbType.Numeric;
                        break;
                    }
                case Type _ when type == typeof(Int32):
                    {
                        sqlDbType = NpgsqlDbType.Integer;
                        break;
                    }
                case Type _ when type == typeof(Int16):
                    {
                        sqlDbType = NpgsqlDbType.Smallint;
                        break;
                    }
                case Type _ when type == typeof(Boolean):
                    {
                        sqlDbType = NpgsqlDbType.Bit;
                        break;
                    }
                case Type _ when type == typeof(Int16):
                    {
                        sqlDbType = NpgsqlDbType.Smallint;
                        break;
                    }
                case Type _ when type == typeof(Int64):
                    {
                        sqlDbType = NpgsqlDbType.Bigint;
                        break;
                    }
                default:
                    {
                        break;
                    }
            }

            return new(sqlDbType, length);
        }
    }
}
