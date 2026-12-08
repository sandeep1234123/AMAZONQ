using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IOnGoingSyncDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractOnGoingSyncData(ExternalRequestContext context, DataSet installationData);
    }
}


