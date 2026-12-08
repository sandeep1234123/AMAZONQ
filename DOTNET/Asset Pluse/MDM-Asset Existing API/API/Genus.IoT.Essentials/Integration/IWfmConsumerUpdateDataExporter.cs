using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IWfmConsumerUpdateDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractInstallationData(ExternalRequestContext context, DataSet installationData);
    }
}


