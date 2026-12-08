namespace Genus.IoT.DataPersistence
{
    public class FmsStoreContext : DataStoreContext
    {
        public FmsStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
