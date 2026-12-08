namespace Genus.IoT.DataPersistence
{
    public class MdmsStoreContext : DataStoreContext
    {
        public MdmsStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
            ConnectionStringReadonly = connectionStringReadonly;
        }

        public MdmsStoreContext(string connectionString, ConnectionTypes connectionType)
        {
            ConnectionString = connectionString;
            ConnectionType = connectionType;
        }
    }
}
