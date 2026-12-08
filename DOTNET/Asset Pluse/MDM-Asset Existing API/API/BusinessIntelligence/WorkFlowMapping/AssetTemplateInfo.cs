using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Providers;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;


namespace BusinessIntelligence.WorkFlowMapping
{
    public class AssetTemplatesInfo
    {
        List<AssetTemplateInfo> configurations = null;

        public AssetTemplatesInfo(IConfiguration appSettings, ApplicationUser user)
        {
            string filePath = appSettings.GetFolder("Configuration");
            configurations = BuildAssetTemplatesConfiguration(filePath);
        }

        public AssetTemplateInfo GetAssetsInfo(string Name)
        {
            AssetTemplateInfo result = null;
            result = configurations.GetFindFirstOrDefault(x => x.Name == Name);
            return result;
        }

        public List<AssetTemplateInfo> GetAssetsInfo()
        {
            return configurations;
        }

        private List<AssetTemplateInfo> BuildAssetTemplatesConfiguration(string filePath)
        {
            List<AssetTemplateInfo> assetTemplatesInfo = null;
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(filePath);
                FileInfo files = directoryInfo.GetFiles("AssetTemplates.json").FirstOrDefault();
                TextReader textReader = new StreamReader(files.FullName);
                FileInfo fileInfo = new FileInfo(filePath);
                string json = textReader.ReadToEnd();
                textReader.Close();

                try
                {
                    assetTemplatesInfo = new List<AssetTemplateInfo>();
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    assetTemplatesInfo = JsonSerializer.Deserialize<List<AssetTemplateInfo>>(json, options);
                }
                catch
                {
                }
            }

            return assetTemplatesInfo;
        }
    }

    public class AssetTemplateInfo
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }     
        public string TemplateName { get; set; }
        public string Query { get; set; }
        public Dictionary<string, string> Parameters { get; set; }
    }
}