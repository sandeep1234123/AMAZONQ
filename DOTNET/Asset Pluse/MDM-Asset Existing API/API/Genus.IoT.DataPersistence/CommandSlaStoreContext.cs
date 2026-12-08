namespace Genus.IoT.DataPersistence
{
    public class CommandSlaStoreContext : DataStoreContext
    {
        public CommandSlaStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }

        public CommandSlaStoreContext(string connectionString, ConnectionTypes connectionType)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
        }
    }
}
