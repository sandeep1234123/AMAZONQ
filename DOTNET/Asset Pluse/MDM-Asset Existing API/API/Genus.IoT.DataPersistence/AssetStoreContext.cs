namespace Genus.IoT.DataPersistence
{
    public class AssetStoreContext : DataStoreContext
    {
        public AssetStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
