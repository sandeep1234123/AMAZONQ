using System.Data;
using Microsoft.Extensions.Logging;

namespace Genus.IoT.Essentials.Integration
{
    public interface IConsumerDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractConsumerData(ExternalRequestContext context, DataSet installationData);
    }
}


