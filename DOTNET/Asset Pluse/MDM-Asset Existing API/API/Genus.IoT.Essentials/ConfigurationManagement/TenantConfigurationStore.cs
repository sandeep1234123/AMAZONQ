using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

using Microsoft.Extensions.Configuration;

namespace Genus.IoT.Essentials.ConfigurationManagement
{
    public class TenantConfigurationStore 
    {
        private Dictionary<string, TenantConfiguration> availableConfigurations;

        public TenantConfigurationStore(IConfiguration appSettings)
        {
            string tenantConfigurationStore = appSettings["TenantConfigurationStore"];
            availableConfigurations = BuildConfiguration(tenantConfigurationStore);
        }

        public TenantConfiguration GetTenantConfiguration(string tenantId = "0")
        {
            TenantConfiguration tenantConfiguration = null;

            if (!availableConfigurations.TryGetValue(tenantId, out tenantConfiguration))
            {
                //TODO throw exception
            }

            return tenantConfiguration;
        }

        private Dictionary<string, TenantConfiguration> BuildConfiguration(string tenantConfigurationStore)
        {
            Dictionary<string, TenantConfiguration> tenantConfigs = null;

            if (!String.IsNullOrWhiteSpace(tenantConfigurationStore))
            {
                tenantConfigs = new Dictionary<string, TenantConfiguration>();

                DirectoryInfo configStore = new DirectoryInfo(tenantConfigurationStore);
                FileInfo[] configFiles = configStore.GetFiles("*tenant*.json");

                foreach (FileInfo configFile in configFiles)
                {
                    TextReader textReader = new StreamReader(configFile.FullName);
                    string json = textReader.ReadToEnd();
                    textReader.Close();

                    TenantConfiguration tenantConfig = null;
                    try
                    {
                        tenantConfig = JsonSerializer.Deserialize<TenantConfiguration>(json);
                    }
                    catch (Exception e)
                    {
                        //TODO - Log Exception
                    }

                    if (tenantConfig != null)
                    {
                        tenantConfig.Source = configFile.FullName;
                        tenantConfig.LastModifiedDateTime = configFile.LastWriteTime;

                        tenantConfigs.Add(tenantConfig.TenantIdentifier, tenantConfig);
                    }
                }
            }

            return tenantConfigs;
        }
    }
}
