namespace Genus.IoT.DataPersistence
{
    public class DataSlaStoreContext : DataStoreContext
    {
        public DataSlaStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }

        public DataSlaStoreContext(string connectionString, ConnectionTypes connectionType)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
        }
    }
}
