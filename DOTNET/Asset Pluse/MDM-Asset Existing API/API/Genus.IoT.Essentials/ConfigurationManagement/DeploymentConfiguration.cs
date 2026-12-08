using System.Collections.Generic;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class DeploymentConfiguration : ApplicationConfiguration 
    {
        public Dictionary<string, string> Settings { get; set; }

        public string this[string key]
        {
            get
            {
                return Settings[key];
            }
        }
    }
}


