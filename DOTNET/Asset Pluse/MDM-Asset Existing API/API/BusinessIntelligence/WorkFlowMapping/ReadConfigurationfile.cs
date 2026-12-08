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
    public class ReadConfigurationfile
    {
        private readonly string filePath = null;

        public ReadConfigurationfile(IConfiguration appSettings, ApplicationUser user)
        {
            filePath = appSettings.GetFolder("Configuration");
        }

        public string GetJson(string fileName)
        {
            string json = null;

            if (!string.IsNullOrWhiteSpace(filePath) && !string.IsNullOrWhiteSpace(fileName))
            {
                DirectoryInfo directoryInfo = new DirectoryInfo(filePath);
                FileInfo files = directoryInfo.GetFiles($"*{fileName}*.json").FirstOrDefault();
                if (files != null)
                {
                    TextReader textReader = new StreamReader(files.FullName);
                    FileInfo fileInfo = new FileInfo(filePath);
                    json = textReader.ReadToEnd();
                    textReader.Close();
                }
            }

            return json;
        }

    }
}
