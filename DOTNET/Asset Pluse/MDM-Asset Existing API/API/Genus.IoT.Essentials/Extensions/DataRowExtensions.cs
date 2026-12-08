using System;
using System.Data;
using System.Collections.Generic;
namespace Genus.IoT.Essentials.Extensions
{
    public static class DataRowExtensions
    {
        public static int ReadInteger(this DataRow dataRow, string columName, int defaultValue = 0)
        {
            object valueFromDatabase = dataRow[columName];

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
        public static int? ReadNullableInteger(this DataRow dataRow, string columName, int? defaultValue = null)
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToInt32(valueFromDatabase);
            }

        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public static string ReadString(this DataRow dataRow, string columName, string defaultValue = "")
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return (string)valueFromDatabase;
            }
        }

        public static string ReadTryGetValue(this DataRow dataRow, string columnName, string defaultValue = "")
        {
            if (dataRow == null || columnName == null)
                return defaultValue;

            if (!dataRow.Table.Columns.Contains(columnName))
                return defaultValue;

            object raw = dataRow[columnName];

            if (raw == null || raw == DBNull.Value)
                return defaultValue;

            string value = raw.ToString();

            if (string.IsNullOrWhiteSpace(value) ||
                string.Equals(value, "DBNull", StringComparison.OrdinalIgnoreCase))
                return defaultValue;

            return value;
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public static bool ReadBool(this DataRow dataRow, string columName, bool defaultValue = false)
        {
            object valueFromDatabase = dataRow[columName];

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
        public static decimal ReadDecimal(this DataRow dataRow, string columName, 
            decimal defaultValue = 0)
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToDecimal(valueFromDatabase);
            }
        }
        public static decimal? ReadNullableDecimal(this DataRow dataRow, string columName, decimal? defaultValue = null)
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToDecimal(valueFromDatabase);
            }
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public static byte ReadByte(this DataRow dataRow, string columName, byte defaultValue = 0)
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToByte(valueFromDatabase);
            }
        }

        /// <summary>
        /// This will use to read the Integer value from the Result set
        /// </summary>
        /// <param name="valueFromDatabase"></param>
        /// <param name="defaultValue"></param>
        /// <returns></returns>
        public static DateTime ReadDateTime(this DataRow dataRow, string columName, DateTime defaultValue = new DateTime())
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToDateTime(valueFromDatabase);
            }
        }
        public static DateTime? ReadNullableDateTime(this DataRow dataRow, string columName, DateTime? defaultValue = null)
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToDateTime(valueFromDatabase);
            }
        }

        public static long ReadLong(this DataRow dataRow, string columName, long defaultValue = 0)
        {
            object valueFromDatabase = dataRow[columName];

            long returnValue = 0;
            if (valueFromDatabase is DBNull)
            {
                returnValue = defaultValue;
            }
            else
            {
                returnValue = Convert.ToInt64(valueFromDatabase);
            }

            return returnValue;

        }
        public static long? ReadNullableLong(this DataRow dataRow, string columName, long? defaultValue = null)
        {
            object valueFromDatabase = dataRow[columName];

            if (valueFromDatabase is DBNull)
            {
                return defaultValue;
            }
            else
            {
                return Convert.ToInt64(valueFromDatabase);
            }

        }
    }
}
