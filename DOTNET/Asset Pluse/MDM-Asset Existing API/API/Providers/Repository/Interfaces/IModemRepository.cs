using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System.Collections.Generic;
using System.Data;


namespace Providers.Repository.Interfaces
{
    public interface IModemRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(Modem modem, int tenantID, int userID);
        DataTable GetModemStatusHistory(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        string GetModemStatus(string modemNumber, int tenantID, int userID, bool isDebuggingEnabled = false);
        bool Update(Modem modem, int tenantID, int userID);
        (bool, string) DeleteAssociation(string modemNumber);
        (bool, string) DeleteModem(string modemNumber);
        void AddModemSeals(string modemNumber, List<ModemSeal> meterSeals, int userID);
    }
}
