using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace BusinessIntelligence.WorkFlowMapping
{
    public class MeterInstallationWorkFlow
    {
        Dictionary<string, InstallationMappingField> configurations = null;

        public MeterInstallationWorkFlow(IConfiguration appSettings, ApplicationUser user)
        {
            string filePath = appSettings.GetFolder("WorkFlow");
            configurations = BuildMeterInstallationWorkFlow(filePath);
        }

        public List<string> GetApplicableStatuses(string workType)
        {
            List<string> value = null;

            if (configurations.TryGetValue(workType, out InstallationMappingField val))
            {
                List<string> res = val.ApplicableStatuses;
                if (res != null && res.Count > 0)
                {
                    value = new List<string>(res);
                }
            }

            return value;
        }

        public string GetFinalStatus(string workType, string map = null)
        {
            string value = null;

            if (configurations.TryGetValue(workType, out InstallationMappingField val))
            {
                value = val.DefaultStatus;
                Dictionary<string, string> res = val.Mapped;
                if (res != null && res.Count > 0)
                {
                    if (map != null)
                    {
                        if (res.TryGetValue(map, out string mapData))
                        {
                            value = mapData;
                        }
                    }
                }
            }

            return value;
        }

        private Dictionary<string, InstallationMappingField> BuildMeterInstallationWorkFlow(string filePath)
        {
            Dictionary<string, InstallationMappingField> dictionary = null;
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                dictionary = new Dictionary<string, InstallationMappingField>(StringComparer.OrdinalIgnoreCase);
                DirectoryInfo directoryInfo = new DirectoryInfo(filePath);
                FileInfo[] files = directoryInfo.GetFiles("*InstallationWorkFlow*.json");

                foreach (FileInfo file in files)
                {
                    TextReader textReader = new StreamReader(file.FullName);
                    string json = textReader.ReadToEnd();
                    textReader.Close();

                    JsonSerializerOptions options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    dictionary = JsonSerializer.Deserialize<Dictionary<string, InstallationMappingField>>(json, options);
                    dictionary = new Dictionary<string, InstallationMappingField>(dictionary, StringComparer.OrdinalIgnoreCase);
                }
            }

            return dictionary;
        }
    }

    public class InstallationWorkFlowData
    {
        public InstallationMappingField Installation { get; set; }
        public InstallationMappingField Replacement { get; set; }
        public InstallationMappingField MoveOut { get; set; }
    }

    public class InstallationMappingField
    {
        public List<string> ApplicableStatuses { get; set; }
        public string DefaultStatus { get; set; }
        public Dictionary<string, string> Mapped { get; set; }
    }
}
