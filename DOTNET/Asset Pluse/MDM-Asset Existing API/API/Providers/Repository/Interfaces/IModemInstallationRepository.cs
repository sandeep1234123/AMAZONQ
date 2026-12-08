using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;


namespace Providers.Repository.Interfaces
{
    public interface IModemInstallationRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string ModemNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet GetInstallatedModemDetails(string ModemNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(ModemInstallation installationDetails, string updateStatus, int? OfficeHierarchyId, int tenantID, int userID);        
        bool Update(ModemInstallation installationDetails, int tenantID, int userID);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable SelectConsumer(string consumerNumber);
        DataTable GetInstallatedModemByConsumerNumber(string consumerNumber);
        DataTable GetInstallatedModem(List<string> ModemNumbers);
    }
}
