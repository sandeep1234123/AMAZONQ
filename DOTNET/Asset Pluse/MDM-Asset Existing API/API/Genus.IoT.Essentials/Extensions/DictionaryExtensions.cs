using System;
using System.Data;

namespace Genus.IoT.Essentials.Extensions
{
    public static class DictionaryExtensions
    {
        public static int ReadInteger(this Dictionary<string, string> dataRow, string columName, int defaultValue = 0)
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
        public static int? ReadNullableInteger(this Dictionary<string, string> dataRow, string columName, int? defaultValue = null)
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
        public static string ReadString(this Dictionary<string, string> dataRow, string columName, string defaultValue = "")
        {
            if (dataRow == null)
                return defaultValue;

            if (columName == null)
                return defaultValue;

            if (dataRow.TryGetValue(columName, out string value))
            {
                // Handle null, empty, or string "DBNull"
                if (string.IsNullOrEmpty(value) || value is DBNull || string.Equals(value, "DBNull", StringComparison.OrdinalIgnoreCase))
                    return defaultValue;

                return value;
            }

            return defaultValue;

            //object valueFromDatabase = dataRow[columName];

            //if (valueFromDatabase is DBNull)
            //{
            //    return defaultValue;
            //}
            //else
            //{
            //    return (string)valueFromDatabase;
            //}
        }
        public static decimal ReadDecimal(this Dictionary<string, string> dataRow, string columName,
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
        public static decimal? ReadNullableDecimal(this Dictionary<string, string> dataRow, string columName, decimal? defaultValue = null)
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
        public static byte ReadByte(this Dictionary<string, string> dataRow, string columName, byte defaultValue = 0)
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
        public static DateTime ReadDateTime(this Dictionary<string, string> dataRow, string columName, DateTime defaultValue = new DateTime())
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
        public static DateTime? ReadNullableDateTime(this Dictionary<string, string> dataRow, string columName, DateTime? defaultValue = null)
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
        public static long ReadLong(this Dictionary<string, string> dataRow, string columName, long defaultValue = 0)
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
        public static long? ReadNullableLong(this Dictionary<string, string> dataRow, string columName, long? defaultValue = null)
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
