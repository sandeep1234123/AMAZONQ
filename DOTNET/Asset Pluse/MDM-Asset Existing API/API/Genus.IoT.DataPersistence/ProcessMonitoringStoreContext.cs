namespace Genus.IoT.DataPersistence
{
    public class ProcessMonitoringStoreContext : DataStoreContext
    {
        public ProcessMonitoringStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }

        public ProcessMonitoringStoreContext(string connectionString, ConnectionTypes connectionType)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
        }
    }
}
