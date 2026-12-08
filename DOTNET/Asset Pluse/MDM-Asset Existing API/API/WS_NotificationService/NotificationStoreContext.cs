using Genus.IoT.DataPersistence;

namespace WS_NotificationService
{
    public class NotificationStoreContext : DataStoreContext
    {
        public NotificationStoreContext(string connectionString, ConnectionTypes connectionType, string connectionStringReadonly = null)
        {
            base.ConnectionString = connectionString;
            base.ConnectionType = connectionType;
            base.ConnectionStringReadonly = connectionStringReadonly;
        }
    }
}
