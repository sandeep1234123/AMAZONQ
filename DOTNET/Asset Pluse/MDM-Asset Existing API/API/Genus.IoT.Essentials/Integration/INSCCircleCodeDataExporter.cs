using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface INSCCircleCodeDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractInstallationData(ExternalRequestContext context, DataSet installationData);
    }
}


