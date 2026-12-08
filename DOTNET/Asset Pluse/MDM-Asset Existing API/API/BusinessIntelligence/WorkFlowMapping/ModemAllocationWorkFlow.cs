using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace BusinessIntelligence.WorkFlowMapping
{
    public class ModemAllocationWorkFlow
    {
        Dictionary<string, Dictionary<string, string>> configurations = null;

        public ModemAllocationWorkFlow(IConfiguration appSettings, ApplicationUser user)
        {
            string filePath = appSettings.GetFolder("WorkFlow");
            configurations = BuildMeterAllocationWorkFlow(filePath);
        }

        public Dictionary<string, string> GetAllocationStatuses(string workType)
        {
            Dictionary<string, string> value = null;

            if (!configurations.TryGetValue(workType, out value))
            {
            }

            return value;
        }

        public List<string> GetElibilityMeterStatuses(string workType)
        {
            return GetAllocationStatuses(workType).Select(x => x.Key).ToList();
        }

        public List<string> GetFinalMeterStatuses(string workType)
        {
            return GetAllocationStatuses(workType).Select(x => x.Value).ToList();
        }

        public string GetFinalMeterStatus(Dictionary<string, string> allocationMeterStatus, string currentStatus)
        {
            return allocationMeterStatus?.FirstOrDefault(x => x.Key == currentStatus).Value;
        }

        private Dictionary<string, Dictionary<string, string>> BuildMeterAllocationWorkFlow(string filePath)
        {
            Dictionary<string, Dictionary<string, string>> dictionary = null;
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(filePath);
                FileInfo files = directoryInfo.GetFiles("*ModemAllocationWorkFlow*.json").FirstOrDefault();
                TextReader textReader = new StreamReader(files.FullName);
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
                                var code = innerList["currentStatus"];
                                var defaultValue = innerList["finalStatus"];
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
