using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IDTInstallationDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractInstallationData(ExternalRequestContext context, DataSet installationData);
    }
}


