using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IDtcCorrectionDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractInstallationData(ExternalRequestContext context, DataSet installationData);
    }
}


