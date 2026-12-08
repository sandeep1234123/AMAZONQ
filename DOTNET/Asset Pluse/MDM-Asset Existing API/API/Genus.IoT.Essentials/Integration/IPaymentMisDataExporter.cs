using Microsoft.Extensions.Logging;
using System.Data;

namespace Genus.IoT.Essentials.Integration
{
    public interface IPaymentMisDataExporter
    {
        ILogger Logger { get; set; }
        string ExtractMisPaymentData(ExternalRequestContext context, DataSet dataSet);
    }
}
