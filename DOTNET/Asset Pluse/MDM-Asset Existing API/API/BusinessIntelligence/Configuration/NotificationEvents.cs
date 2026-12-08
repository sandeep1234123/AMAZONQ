using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BusinessIntelligence.Configuration
{
    public class NotificationConfigurations
    {
        public Dictionary<string, Dictionary<string, bool>> configurations = null;

        public NotificationConfigurations(IConfiguration appSettings, ApplicationUser user)
        {
            string filePath = appSettings.GetFolder("WorkFlow");
            configurations = BuildNotificationEventconfigurations(filePath);
        }

        public bool IsNotificationEventActive(string catagary, string eventname)
        {
            bool value = false;

            if (configurations.TryGetValue(catagary, out Dictionary<string, bool> ent))
            {
                if (ent.TryGetValue(eventname, out bool val))
                {
                    value = val;
                }
            }

            return value;
        }

        private Dictionary<string, Dictionary<string, bool>> BuildNotificationEventconfigurations(string filePath)
        {
            Dictionary<string, Dictionary<string, bool>> dictionary = null;
            if (!string.IsNullOrWhiteSpace(filePath))
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(filePath);
                FileInfo files = directoryInfo.GetFiles("*NotificationConfiguration*.json").FirstOrDefault();
                TextReader textReader = new StreamReader(files.FullName);
                string json = textReader.ReadToEnd();
                textReader.Close();

                try
                {
                    var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

                    var configurations = JsonSerializer.Deserialize<List<NotificationEvent>>(json);

                    if (configurations != null && configurations.Count > 0)
                    {
                        dictionary = new Dictionary<string, Dictionary<string, bool>>();

                        foreach (var kvp in configurations)
                        {
                            var innerDict = new Dictionary<string, bool>();
                            foreach (var innerList in kvp.Actions)
                            {
                                innerDict[innerList.ActionName] = Convert.ToBoolean(innerList.EnableNotification);
                            }

                            dictionary[kvp.ModuleName] = innerDict;
                        }
                    }
                }
                catch(Exception ex)
                {
                }
            }

            return dictionary;
        }

        class NotificationEvent
        {
            public string ModuleName { get; set; }
            public List<ActionConfig> Actions { get; set; }
        }

        class ActionConfig
        {
            public string ActionName { get; set; }
            public bool EnableNotification { get; set; }
        }
    }
}
