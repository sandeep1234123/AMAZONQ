using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.IoT.DataPersistence
{
    public class SOAppContext : DataStoreContext
    {
        public SOAppContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }

        public SOAppContext(string connectionString, ConnectionTypes connectionType)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
        }
    }
}
