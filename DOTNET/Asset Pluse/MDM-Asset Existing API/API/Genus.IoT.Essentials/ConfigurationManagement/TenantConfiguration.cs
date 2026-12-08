using System;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class TenantConfiguration
    {
        public string TenantIdentifier { get; set; }
        public string TenantName { get; set; }
        
        public string Source { get; set; }
        public string Version { get; set; }
        public DateTime LastModifiedDateTime { get; set; }

        public OrganisationConfiguration OrgConfig { get; set; }
        public SystemConfiguration SysConfig { get; set; }
        public DeploymentConfiguration DeploymentConfig { get; set; }
    }
}
