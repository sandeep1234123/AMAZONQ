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
                // Pass the same connection string for consistent helper behavior
                var internalHelper = new DataLibraryHelper(this.connectionString);
                action(internalHelper, transaction);
                transaction.Commit();
            }
            catch (PostgresException ex)
            {
                // Always roll back first to avoid a completed transaction exception
                transaction.Rollback();

                //  Handle specific PostgreSQL error codes
                switch (ex.SqlState)
                {
                    case "23505": // Unique violation (duplicate key)
                                  // Example: unique constraint "ixinstall_mtrno" violation
                        throw DataPersistenceException.GetInstance(
                            new Exception($"Duplicate entry detected. Constraint: {ex.ConstraintName}, Message: {ex.MessageText}"),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    case "23503": // Foreign key violation
                        throw DataPersistenceException.GetInstance(
                            new Exception($"Foreign key constraint failed: {ex.ConstraintName}"),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    case "23502": // Not null violation
                        throw DataPersistenceException.GetInstance(
                            new Exception($"Null value not allowed for required column: {ex.ColumnName}"),
                            memberName,
                            sourceFilePath,
                            sourceLineNumber,
                            "ExecuteInTransaction",
                            null
                        );

                    default:
                        // Unknown Postgres error — rethrow generic persistence exception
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
                // Fallback for any non-Postgres exceptions
                transaction.Rollback();

                // Optionally: inspect inner exception or log for debugging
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