using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Data;


namespace Providers.Repository.Interfaces
{
    public interface IModemReplacementRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string meterNumber, string consumerNumber, DateTime? replacementDate, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(ModemReplacement installationDetails, string installationStatus, string ReplacementStatus, int? officeHierarchyId, int tenantID, int userID);
        string GetReplaceMeterDetails(string meterNumber, DateTime? replacementDate, int tenantID, int userID, bool isDebuggingEnabled = false);
    }
}
