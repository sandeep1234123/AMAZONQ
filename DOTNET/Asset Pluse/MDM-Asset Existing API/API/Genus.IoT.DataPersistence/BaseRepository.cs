using System;

namespace Genus.IoT.DataPersistence
{
    public class BaseRepository
    {
        private DataStoreContext StoreContext { get; }
        private KeyKlockStoreContext KeyklockContext { get; }

        protected BaseRepository(DataStoreContext storeContext)
        {
            StoreContext = storeContext;
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        protected int ReadIdentity(object valueFromDatabase, int defaultValue = 0)
        {
            return ConvertToIntger(valueFromDatabase, defaultValue);
        }
        protected int ReadNumberOfRowsAffected(object valueFromDatabase, int defaultValue = 0)
        {
            return ConvertToIntger(valueFromDatabase, defaultValue);
        }

        protected int ReadOperationStatus(object valueFromDatabase, int defaultValue = 0)
        {
            return ConvertToIntger(valueFromDatabase, defaultValue);
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        protected string ReadString(object valueFromDatabase, string defaultValue = "")
        {
            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return (string)valueFromDatabase;
            }
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        protected bool ReadBool(object valueFromDatabase, bool defaultValue = false)
        {
            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToBoolean(valueFromDatabase);
            }
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        //protected decimal ReadDecimal(object valueFromDatabase, decimal defaultValue = 0)
        //{
        //    if (valueFromDatabase is DBNull)
        //    {
        //        return defaultValue;
        //    }
        //    else
        //    {
        //        return Convert.ToDecimal(valueFromDatabase);
        //    }
        //}
        //protected decimal? ReadNullableDecimal(object valueFromDatabase, decimal? defaultValue = null)
        //{
        //    if (valueFromDatabase is DBNull)
        //    {
        //        return defaultValue;
        //    }
        //    else
        //    {
        //        return Convert.ToDecimal(valueFromDatabase);
        //    }
        //}

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        //protected byte ReadByte(object valueFromDatabase, byte defaultValue = 0)
        //{
        //    if (valueFromDatabase is DBNull)
        //    {
        //        return defaultValue;
        //    }
        //    else
        //    {
        //        return Convert.ToByte(valueFromDatabase);
        //    }
        //}

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        //protected DateTime ReadDateTime(object valueFromDatabase, DateTime defaultValue = new DateTime())
        //{
        //    if (valueFromDatabase is DBNull)
        //    {
        //        return defaultValue;
        //    }
        //    else
        //    {
        //        return Convert.ToDateTime(valueFromDatabase);
        //    }
        //}
        protected DateTime? ReadNullableDateTime(object valueFromDatabase, DateTime? defaultValue = null)
        {
            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToDateTime(valueFromDatabase);
            }
        }
        protected DataLibraryHelper GetDataLibraryInstance(bool withTransaction = false)
        {
            DataLibraryHelper dataLibraryHelper = new DataLibraryHelper(StoreContext.ConnectionString);
            return dataLibraryHelper;
        }
        protected DataLibraryHelper GetDataLibraryInstanceForKeyKlockSync(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Keyklock connection string is null or empty.");
            }
            return new DataLibraryHelper(connectionString);
        }
        protected DataLibraryHelper GetDataLibraryInstance(string connectionString)
        {
            DataLibraryHelper dataLibraryHelper = new DataLibraryHelper(connectionString);
            return dataLibraryHelper;
        }
        protected DataLibraryHelper GetDataLibraryInstanceReadOnly(bool withTransaction = false)
        {
            DataLibraryHelper dataLibraryHelper = new DataLibraryHelper(StoreContext.ConnectionStringReadonly);
            return dataLibraryHelper;
        }
        protected virtual string PaginationQuery(string query, string orderByColumnName, string sortOrder,
            int recordsRequested, int startingRecordNumber,
            ParameterCollection parameterCollection)
        {
            parameterCollection.Add<int>("@StartRow", startingRecordNumber);
            parameterCollection.Add<int>("@PageSize", recordsRequested);

            return $"{query}  order by {orderByColumnName} {sortOrder}  " +
                $"OFFSET @StartRow ROWS FETCH NEXT @PageSize ROWS ONLY";
        }
        private int ConvertToIntger(object valueFromDatabase, int defaultValue)
        {
            int returnValue = 0;
            if (valueFromDatabase is DBNull)
            {
                returnValue = defaultValue;
            }
            else
            {
                returnValue = Convert.ToInt32(valueFromDatabase);
            }

            return returnValue;
        }
    }
}
