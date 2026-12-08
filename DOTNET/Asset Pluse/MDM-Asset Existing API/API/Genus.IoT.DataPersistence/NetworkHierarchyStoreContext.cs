namespace Genus.IoT.DataPersistence
{
    public class NetworkHierarchyStoreContext : DataStoreContext
    {
        public NetworkHierarchyStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
