namespace Genus.IoT.DataPersistence
{
    public class NetworkMeteringStoreContext : DataStoreContext
    {
        public NetworkMeteringStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
