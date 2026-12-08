using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;

namespace Genus.IoT.Essentials.Integration
{
    public interface IMeterInstallationRepository
    {
        ILogger Logger { get; set; }
        void UpdateAssetSyncStatus(int id, bool status, DateTime dateTime, string remarks = null, Dictionary<string, object> additionalColumns = null, string meterNumber = null);
    }
}
