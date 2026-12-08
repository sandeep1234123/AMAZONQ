namespace Genus.IoT.DataPersistence
{
    public class MeterStateStoreContext: DataStoreContext
    {
        public MeterStateStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }

        public MeterStateStoreContext(string connectionString, ConnectionTypes connectionType)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
        }
    }
}
