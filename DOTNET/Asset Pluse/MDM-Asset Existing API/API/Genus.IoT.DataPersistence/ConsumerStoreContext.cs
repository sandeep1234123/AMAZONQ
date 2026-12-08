namespace Genus.IoT.DataPersistence
{
    public class ConsumerStoreContext : DataStoreContext
    {
        public ConsumerStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
