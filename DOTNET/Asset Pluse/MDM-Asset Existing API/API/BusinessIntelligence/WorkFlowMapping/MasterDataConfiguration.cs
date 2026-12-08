using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace BusinessIntelligence.WorkFlowMapping
{
    public class MasterDataConfiguration
    {
        Dictionary<string, Dictionary<string, string>> configurations = null;

        public MasterDataConfiguration(IConfiguration appSettings, ApplicationUser user)
        {
            string filePath = appSettings.GetFolder("Configuration");
            configurations = BuildMasterDataConfiguration(filePath);
        }

        public string GetDefaultData(string masterkey, string code)
        {
            string data = string.Empty;

            if (configurations.TryGetValue(masterkey, out Dictionary<string, string> value))
            {
                if (value.TryGetValue(code, out string val))
                {
                    data = val;
                }
            }

            return data;
        }

        public Dictionary<string, string> GetmasterData(string masterkey)
        {
            Dictionary<string, string> value = null;

            if (configurations.TryGetValue(masterkey, out Dictionary<string, string> val))
            {
                value = val;
            }

            return value;
        }

        private Dictionary<string, Dictionary<string, string>> BuildMasterDataConfiguration(string filePath)
        {
            Dictionary<string, Dictionary<string, string>> dictionary = null;
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(filePath);
                FileInfo files = directoryInfo.GetFiles("en-MasterData.json").FirstOrDefault();
                TextReader textReader = new StreamReader(files.FullName);
                FileInfo fileInfo = new FileInfo(filePath);
                string json = textReader.ReadToEnd();
                textReader.Close();

                try
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var deserializedDict = JsonSerializer.Deserialize<Dictionary<string, List<Dictionary<string, string>>>>(json, options);

                    if (deserializedDict != null && deserializedDict.Count > 0)
                    {
                        dictionary = new Dictionary<string, Dictionary<string, string>>();

                        foreach (var kvp in deserializedDict)
                        {
                            var innerDict = new Dictionary<string, string>();
                            foreach (var innerList in kvp.Value)
                            {
                                var code = innerList["code"];
                                var defaultValue = innerList["defaultValue"];
                                innerDict[code] = defaultValue;
                            }

                            dictionary[kvp.Key] = innerDict;
                        }
                    }
                }
                catch
                {
                }
            }

            return dictionary;
        }
    }
}
