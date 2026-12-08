using System;

namespace Genus.IoT.Essentials.Extensions
{
    public static class ObjectExtensions
    {
        public static bool IsNotNullAndNotDBNull(this Object obj)
        {
            return obj is not null && obj != System.DBNull.Value;
        }

        public static bool IsNotNullAndDBNull(this Object obj)
        {
            return obj is not null && obj != System.DBNull.Value;
        }
    }
}
