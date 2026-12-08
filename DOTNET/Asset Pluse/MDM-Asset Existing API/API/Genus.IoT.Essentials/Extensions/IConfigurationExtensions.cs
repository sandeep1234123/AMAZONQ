using Microsoft.Extensions.Configuration;

namespace Genus.IoT.Essentials.Extensions
{
    public static class IConfigurationExtensions
    {
        public static string GetDBConnectionString(this IConfiguration configuration,
           string connectionKey)
        {
            return configuration.GetConnectionString(connectionKey) ??
                configuration.GetConnectionString("Default");
        }
        public static string GetReadonlyDBConnectionString(this IConfiguration configuration,
           string connectionKeyRO, string connectionKey)
        {
            return configuration.GetConnectionString(connectionKeyRO) ??
                configuration.GetConnectionString(connectionKey)??
                configuration.GetConnectionString("Default");
        }

        public static string GetUrl(this IConfiguration configuration,
           string urlKey)
        {
            return configuration.GetSection("Urls")?[urlKey];
        }

        public static string GetFolder(this IConfiguration configuration,
           string folder)
        {
            return configuration.GetSection("Folders")?[folder];
        }
        public static string GetSystemBehavior(this IConfiguration configuration,
           string systemBehavior)
        {
            return configuration.GetSection("SystemBehavior")?[systemBehavior];
        }
        public static string DatabaseDateTimeFormat(this IConfiguration configuration)
        {
            string databaseDateFormat = configuration.GetSection("SystemConfiguration")?["DatabaseDateFormat"];
            return !string.IsNullOrEmpty(databaseDateFormat) ? databaseDateFormat : "yyyy-MM-dd HH:mm:ss";
        }
        public static string CommandMaxValidityPeriod(this IConfiguration configuration)
        {
            string commandMaxValidityPeriod = GetSystemBehavior(configuration, "CommandMaxValidityPeriod");
            return !string.IsNullOrEmpty(commandMaxValidityPeriod) ? commandMaxValidityPeriod : "7";
        }
        public static string GetSystemConfiguration(this IConfiguration configuration,
           string systemConfiguration)
        {
            return configuration.GetSection("SystemConfiguration")?[systemConfiguration];
        }

        public static bool ComputeEventDuration(this IConfiguration configuration)
        {
            string computeEventDuration = GetSystemBehavior(configuration, "ComputeEventDuration");
            return !string.IsNullOrEmpty(computeEventDuration) ? System.Convert.ToBoolean(computeEventDuration) : false;
        }
    }
}
