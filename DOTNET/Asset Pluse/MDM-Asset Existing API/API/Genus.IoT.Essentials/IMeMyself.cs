using System;
using Microsoft.Extensions.Configuration;

namespace Genus.IoT.Essentials
{
    public static class IMeMyself
    {
        public static string Name { get; set; }

        public static string ServerName { get; private set; }

        public static string PhysicalProcess { get; set; }

        public static String IPAddress { get; set; }

        public static string Version { get; set; } = "1.0.0.0";

        public static void ConfigureItself(IConfiguration configuration)
        {
            ServerName = System.Environment.MachineName;
            PhysicalProcess = System.Diagnostics.Process.GetCurrentProcess().ProcessName;

            IConfigurationSection imemyself = configuration.GetSection("IMeMyself");
            if(imemyself is not null)
            {
                Name = imemyself["Name"];
                IPAddress = imemyself["IPAddress"];
                Version = imemyself["Version"];
            }
        }

        public static string ToString()
        {
            return $"Name: {Name}" +
                $", ServerName: {ServerName}" +
                $", PhysicalProcess: {PhysicalProcess}" +
                $", IPAddress: {IPAddress}" +
                $", Version:{Version}";
        }
    }
}
