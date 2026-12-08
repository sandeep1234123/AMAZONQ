using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.Text;
using System.Runtime.CompilerServices;

namespace Genus.IoT.DataPersistence
{
    public sealed class DataLibraryHelper : IDisposable
    {
        string connectionString = null;
        public DataLibraryHelper(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public object SQLExecuteNonQuery(string command, ParameterCollection parameterList, bool returnIdentity = false, [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
        {
            SqlCommand sqlCommand = new SqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            return ExecuteNonQuery(sqlCommand, parameterList, returnIdentity,
                memberName: memberName, sourceFilePath: sourceFilePath, sourceLineNumber: sourceLineNumber);
        }
        public object SQLExecuteStoreProcedure(string procedureName, ParameterCollection parameterList,
            bool isOperationStatusRequired = false,
            [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
        {
            SqlCommand sqlCommand = new SqlCommand();
            SqlParameter sqlParameter = new SqlParameter();
            object returnValue = null;
            try
            {
                sqlCommand.Connection = ActiveConnection(this.connectionString);
                sqlCommand.CommandType = CommandType.StoredProcedure;
                sqlCommand.CommandText = procedureName;
                sqlCommand.Parameters.Clear();

                if (parameterList?.Parameters.Count > 0)
                {
                    foreach (DictionaryEntry parameter in parameterList.Parameters)
                    {
                        sqlParameter = sqlCommand.Parameters.AddWithValue(parameter.Key.ToString(), parameter.Value);
                        sqlParameter.Direction = ParameterDirection.Input;
                    }
                }
                if (isOperationStatusRequired)
                {
                    sqlCommand.Parameters.Add("@OperationStatus", SqlDbType.NVarChar, 100);
                    sqlCommand.Parameters["@OperationStatus"].Direction = ParameterDirection.Output;
                }
                returnValue = sqlCommand.ExecuteScalar();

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
            [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
        {
            int returnValue = 0;
            SqlCommand sqlCommand = new SqlCommand();
            sqlCommand.Connection = ActiveConnection(this.connectionString);

            try
            {
                using (SqlBulkCopy sqlBulkCopy = new SqlBulkCopy(sqlCommand.Connection, SqlBulkCopyOptions.FireTriggers, null))
                {
                    sqlBulkCopy.DestinationTableName = dataTable.TableName;
                    foreach (DataColumn col in dataTable.Columns)
                    {
                        sqlBulkCopy.ColumnMappings.Add(col.ColumnName, col.ColumnName);
                    }

                    sqlBulkCopy.WriteToServer(dataTable);
                }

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
            [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
        {
            SqlCommand sqlCommand = new SqlCommand();
            sqlCommand.Connection = ActiveConnection(this.connectionString);

            try
            {
                using (SqlBulkCopy sqlBulkCopy = new SqlBulkCopy(sqlCommand.Connection))
                {
                    sqlBulkCopy.DestinationTableName = dataTable.TableName;
                    foreach (DataColumn col in dataTable.Columns)
                    {
                        sqlBulkCopy.ColumnMappings.Add(col.ColumnName, col.ColumnName);
                    }

                    dataTable.Columns.Add("OperationStatus", typeof(Int32));
                    foreach (DataRow item in dataTable.Rows)
                    {
                        int operationStatus = 1;
                        try
                        {
                            sqlBulkCopy.WriteToServer(new DataRow[] { item });
                        }
                        catch (Exception ex)
                        {
                            operationStatus = 2;
                        }

                        item["OperationStatus"] = operationStatus;
                    }
                }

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
        }
        public void InsertUpdateDeleteDataTableRowByRow(DataTable dataTable, string sqlQuery,
            [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
        {
            try
            {
                dataTable.Columns.Add("OperationStatus", typeof(Int32));
                foreach (DataRow row in dataTable.Rows)
                {
                    SqlCommand sqlCommand = new SqlCommand();

                    sqlCommand.CommandType = CommandType.Text;
                    sqlCommand.CommandText = sqlQuery;

                    ParameterCollection parameterList = new ParameterCollection();
                    foreach (DataColumn column in dataTable.Columns)
                    {
                        if (column.ColumnName != "OperationStatus")
                        {
                            string columnName = column.ColumnName;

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
        public DataTable SQLGetDataTable(string command, ParameterCollection parameterList,
             [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
             [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
             [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
        {
            DataTable oSQLDT = new DataTable();
            SqlCommand sqlCommand = new SqlCommand();
            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            SqlDataAdapter sqlDataAdpater = new SqlDataAdapter(command, this.connectionString);
            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlDataAdpater.SelectCommand.Parameters.AddWithValue(parameter.Key.ToString(), parameter.Value);
                }
            }

            try
            {
                sqlDataAdpater.Fill(oSQLDT);
            }
            catch (Exception exception)
            {
                DataPersistenceException dataPersistenceException = DataPersistenceException.GetInstance(exception, memberName,
                   sourceFilePath, sourceLineNumber, command, parameterList?.Parameters);

                throw dataPersistenceException;
            }
            finally
            {
                CloseConnection(sqlCommand.Connection);
            }

            return oSQLDT;
        }
        public DataTable SQL_GetDataTable(string query, ParameterCollection parameterList,
            DataTable dataTable = null,
            [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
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

            SqlCommand sqlCommand = new SqlCommand();
            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = query;
            sqlCommand.Parameters.Clear();

            try
            {
                if (parameterList?.Parameters.Count > 0)
                {
                    foreach (DictionaryEntry parameter in parameterList.Parameters)
                    {
                        sqlCommand.Parameters.AddWithValue(parameter.Key.ToString(), parameter.Value);
                    }
                }

                sqlCommand.Connection = ActiveConnection(this.connectionString);
                SqlDataAdapter sqlAdapter = new SqlDataAdapter(sqlCommand);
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
            [System.Runtime.CompilerServices.CallerMemberName] string memberName = "",
            [System.Runtime.CompilerServices.CallerFilePath] string sourceFilePath = "",
            [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = 0)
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

        //TODO - this method is never tested for Sql Server
        public int UpdateDataTableRowByRow(DataTable dataTable, string primaryKey,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            int rowsAffected = 0;
            SqlCommand sqlCommand = new SqlCommand();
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

                    //var mappedType = GetMappedType(column.DataType);
                    //sqlCommand.Parameters.Add(new SqlParameter("@" + columnName, mappedType.dbType, mappedType.size, columnName));
                }
                updateStatement.Length = updateStatement.Length - 1;
                string sqlQuery = $"Update {dataTable.TableName} SET {updateStatement} WHERE {primaryKey} = @{primaryKey}";
                sqlCommand.CommandText = sqlQuery;

                SqlDataAdapter sqlDataAdapter = new SqlDataAdapter("SELECT * FROM METERS", sqlCommand.Connection);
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
                    catch (Exception ex)
                    {
                        operationStatus = 2;
                    }

                    item["OperationStatus"] = operationStatus;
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
          SqlTransaction sqlTransaction = null,
          bool closeConnectionOnError = true,
          string memberName = "", string sourceFilePath = "", int sourceLineNumber = 0)
        {
            SqlCommand sqlCommand = new SqlCommand();

            sqlCommand.CommandType = CommandType.Text;
            sqlCommand.CommandText = command;

            object returnValue = null;
            bool errorInExecution = false;

            if (parameterList?.Parameters.Count > 0)
            {
                foreach (DictionaryEntry parameter in parameterList.Parameters)
                {
                    sqlCommand.Parameters.Add(new SqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            sqlCommand.Connection = sqlTransaction is null ? ActiveConnection(this.connectionString) : sqlTransaction.Connection;

            sqlCommand.Transaction = sqlTransaction ?? sqlCommand.Connection.BeginTransaction("SqlTransaction");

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
        public void Dispose()
        {
        }
        private object ExecuteNonQuery(SqlCommand sqlCommand, ParameterCollection parameterList, bool returnIdentity,
          SqlTransaction sqlTransaction = null,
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
                    sqlCommand.Parameters.Add(new SqlParameter(parameter.Key.ToString(), parameter.Value));
                }
            }

            if (returnIdentity)
            {
                sqlCommand.CommandText += ";SELECT SCOPE_IDENTITY();";
            }

            sqlCommand.Connection = sqlTransaction is null ? ActiveConnection(this.connectionString) : sqlTransaction.Connection;

            sqlCommand.Transaction = sqlTransaction ?? sqlCommand.Connection.BeginTransaction("SqlTransaction");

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
        private SqlConnection ActiveConnection(string connectionString)
        {
            SqlConnection oSQLConn = new SqlConnection(connectionString);
            oSQLConn.Open();
            return oSQLConn;
        }
        private void CloseConnection(SqlConnection conn)
        {
            if (conn != null && conn.State != ConnectionState.Closed)
            {
                conn.Close();
            }
        }
        public static string DATEADD(int increment, string expression)
        {
            return $" DATEADD(day, {increment}, {expression}) ";
        }
        public static string DATEADD(int increment)
        {
            return $" DATEADD(day, {increment}, GETDATE()) ";
        }
        public static string DATEPART(string expression)
        {
            return $" DATEPART(hour,{expression}) ";
        }
        public static string HourDifference(string expressionStartingDate, string expressionEndingDate = "getdate()")
        {
            return $" DATEDIFF(hour, {expressionStartingDate},{expressionEndingDate}) ";
        }
        public static string DayDifference(string expressionStartingDate, string expressionEndingDate = "getdate()")
        {
            return $" DATEDIFF(day, {expressionStartingDate},{expressionEndingDate}) ";
        }
        public static string SubtractDays(int numberOfDays, string expressionStartingDate = "GETDATE()")
        {
            return $" Cast({expressionStartingDate}-{numberOfDays} AS DATE)  ";
        }
        public static int GetBoolValue(bool expressionValue)
        {
            int returnValue = 0;
            if (expressionValue)
            {
                returnValue = 1;
            }

            return returnValue;
        }
        public static string CaseInsensitiveLike()
        {
            return "Like";
        }
        public static string SecondsDifference(string expressionStartingDate, string expressionEndingDate = "getdate()")
        {
            return $" DATEDIFF(Second, {expressionStartingDate},{expressionEndingDate}) ";
        }
        public static string GetDateTimeWithoutSeconds(string expressionDate = "NOW()")
        {
            return $" CAST({expressionDate}  AS smalldatetime) ";
        }
        public static string GetDatePart(string expressionDate)
        {
            return $"CAST({expressionDate} AS DATE) ";
        }
        public static string GetMonthYearPart(string expressionDate)
        {
            return $"DATEADD(month, DATEDIFF(month, 0, {expressionDate}), 0)";
        }
        public static string GreatestOfThree(string  column1, string column2,string column3)
        {
            return $" MAX(CASE WHEN {column1} >= {column2} AND {column1} >= {column3} THEN {column1}   " +
                $" WHEN {column2} >= {column1} AND {column2} >= {column3} THEN {column2}  " +
                $" ELSE {column3} END)";
        }
    }
}