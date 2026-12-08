namespace Genus.IoT.DataPersistence
{
    public class DataStoreContext
    {
        private string connectionStringReadonly = null;
        public string ConnectionString { get; set; }
        public string ConnectionStringReadonly 
        {
            get 
            {
                return connectionStringReadonly;
            }
            set 
            {
                if(System.String.IsNullOrWhiteSpace(value))
                {
                    connectionStringReadonly = ConnectionString;
                }
                else
                {
                    connectionStringReadonly = value;
                }
            }
        }
        public ConnectionTypes ConnectionType { get; set; }
        public enum ConnectionTypes
        {
            sql,
            postgres
        }
    }
}
