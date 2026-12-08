using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IMeterInstallationDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractInstallationData(ExternalRequestContext context, DataSet installationData);
        TResponse
            ExecutePostRequestAsync<TResponse>(DataPostConfiguration postConfiguration,
            Object content, string messageID)
            where TResponse : class;
    }
}


