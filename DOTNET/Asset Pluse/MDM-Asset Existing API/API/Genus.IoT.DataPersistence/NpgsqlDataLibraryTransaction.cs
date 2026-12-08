using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Genus.IoT.DataPersistence
{
    public sealed partial class DataLibraryHelper
    {
        /// <summary>
        /// Executes the provided action within a PostgreSQL transaction using a new connection.
        /// </summary>
        public void ExecuteInTransaction(
    Action<DataLibraryHelper, NpgsqlTransaction> action,
    [CallerMemberName] string memberName = "",
    [CallerFilePath] string sourceFilePath = "",
    [CallerLineNumber] int sourceLineNumber = 0)
        {
            using var conn = new NpgsqlConnection(this.connectionString);
            conn.Open();

            using var transaction = conn.BeginTransaction();

            try
            {
                // Create helper instance
                // NOTE: If helper internally creates new connections, transaction will not apply.
                // Ideally helper should accept the same connection instance.
                var internalHelper = new DataLibraryHelper(this.connectionString);

                // Execute the caller action inside transaction
                action(internalHelper, transaction);

                // Commit transaction if everything succeeded
                transaction.Commit();
            }
            catch (PostgresException ex)
            {
                // IMPORTANT: Always rollback safely.
                // If transaction already completed, Rollback() throws exception.
                try
                {
                    if (transaction?.Connection != null)
                        transaction.Rollback();
                }
                catch
                {
                    // Ignore rollback failure (transaction may already be closed)
                }

                // Handle common PostgreSQL error codes
                switch (ex.SqlState)
                {
                    case "23505": // Unique violation (duplicate key)
                        throw DataPersistenceException.GetInstance(
                            new Exception(
                                $"Duplicate entry detected. Constraint: {ex.ConstraintName}. Detail: {ex.Detail}",
                                ex),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    case "23503": // Foreign key violation
                        throw DataPersistenceException.GetInstance(
                            new Exception(
                                $"Foreign key constraint failed: {ex.ConstraintName}. Detail: {ex.Detail}",
                                ex),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    case "23502": // NOT NULL violation
                        throw DataPersistenceException.GetInstance(
                            new Exception(
                                $"Null value not allowed for required column: {ex.ColumnName}",
                                ex),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    case "42703": // Undefined column
                        throw DataPersistenceException.GetInstance(
                            new Exception(
                                $"Column does not exist in database. Column: {ex.ColumnName}",
                                ex),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    case "42601": // SQL syntax error
                        throw DataPersistenceException.GetInstance(
                            new Exception(
                                $"SQL syntax error detected in query. Message: {ex.MessageText}",
                                ex),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    default:
                        // Unknown Postgres error
                        throw DataPersistenceException.GetInstance(
                            ex,
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );
                }
            }
            catch (Exception ex)
            {
                // Handle any non-PostgreSQL exception
                try
                {
                    if (transaction?.Connection != null)
                        transaction.Rollback();
                }
                catch
                {
                    // Ignore rollback failure
                }

                // Wrap exception with persistence exception for logging
                throw DataPersistenceException.GetInstance(
                    ex,
                    memberName,
                    sourceFilePath,
                    sourceLineNumber,
                    "ExecuteInTransaction",
                    null
                );
            }
        }

        public object SQLExecuteNonQueryTranscation(
           string command,
           ParameterCollection parameterList,
           bool returnIdentity,
           NpgsqlTransaction transaction,
           bool closeConnectionOnError = true,
           string memberName = "",
           string sourceFilePath = "",
           int sourceLineNumber = 0)
        {
            var sqlCommand = new NpgsqlCommand
            {
                CommandType = System.Data.CommandType.Text,
                CommandText = command
            };

            return ExecuteNonQuery(
                sqlCommand,
                parameterList,
                returnIdentity,
                transaction,
                closeConnectionOnError,
                memberName,
                sourceFilePath,
                sourceLineNumber);
        }

        /// <summary>
        /// Executes a function with a result within a PostgreSQL transaction and returns the result.
        /// </summary>
        public T ExecuteInTransaction<T>(Func<DataLibraryHelper, NpgsqlTransaction, T> func,
            [CallerMemberName] string memberName = "",
            [CallerFilePath] string sourceFilePath = "",
            [CallerLineNumber] int sourceLineNumber = 0)
        {
            using var conn = new NpgsqlConnection(this.connectionString);
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                var internalHelper = new DataLibraryHelper(this.connectionString);
                var result = func(internalHelper, transaction);
                transaction.Commit();
                return result;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                throw DataPersistenceException.GetInstance(
                    ex,
                    memberName,
                    sourceFilePath,
                    sourceLineNumber,
                    "ExecuteInTransaction<T>",
                    null
                );
            }
        }
    }
}