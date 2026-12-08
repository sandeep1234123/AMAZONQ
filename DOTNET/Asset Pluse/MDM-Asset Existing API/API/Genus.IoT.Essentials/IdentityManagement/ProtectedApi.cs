namespace Genus.IoT.Essentials.IdentityManagement
{
    public class ProtectedApi
    {
        public string ID 
        { 
            get
            {
                return this.Uri;
            }
        }

        public string Uri { get; }

        public string Action { get; }

        public ProtectedApi (string uri, string action)
        {
            this.Uri = uri;
            this.Action = action;
        }
    }
}
