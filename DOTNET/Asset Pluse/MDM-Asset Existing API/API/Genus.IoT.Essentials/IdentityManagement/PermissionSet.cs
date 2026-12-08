using System.Collections.Generic;

namespace Genus.IoT.Essentials.IdentityManagement
{
    public class PermissionSet
    {
        private Dictionary<string, ProtectedApi> rawResources;
        public string ID { get; }

        public string DisplayName { get; set; }

        public IReadOnlyList<ProtectedApi> AvailableResources { get; }

        public PermissionSet (string id, List<ProtectedApi> resources)
        {
            this.ID = id;

            rawResources = new Dictionary<string, ProtectedApi>();
            foreach (ProtectedApi resource in resources)
            {
                rawResources.Add(resource.ID, resource);
            }

            this.AvailableResources = resources;
        }

        public bool AllowsAccess(ProtectedApi resourceUnderScrutiny)
        {
            bool allowAccess = false;

            if(rawResources.ContainsKey(resourceUnderScrutiny.ID))
            {
                allowAccess = true;
            }

            return allowAccess;
        }
    }
}
