namespace Genus.IoT.DataPersistence
{
    public class KeyKlockStoreContext : DataStoreContext
    {
        public KeyKlockStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
