using System.Collections.Generic;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IModemInstallationService : IBaseApplicationService
    {
        DataSet GetDetails(string ModemNumber);
        DataSet GetInstallatedModemDetails(string ModemNumber);
        DataTable Search(RangeRequest request);
        DataTable SelectConsumer(string ConsumerName);
        DataTable GetInstallatedModemsByConsumerNumber(string ConsumerNumber);
        DataTable GetInstallatedModems(List<string> ModemNumbers);

    }
}
