using Genus.IoT.Essentials.DataStructures;
using Providers.Repository.Data.DTOs.Request;
using System;
using System.Data;


namespace Providers.Repository.Interfaces
{
    public interface IMoveOutRepository
    {
        DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false);
        DataSet Get(string meterNumber, string consumerNumber, DateTime? moveOutDate, int tenantID, int userID, bool isDebuggingEnabled = false);
        string Add(MeterMoveOut moveOut, string updateStatus, int tenantID, int userID);
        DataTable Search(RangeRequest request, int tenantID, int userID, bool isDebuggingEnabled = false);
        string GetMoveOutMeterDetails(string meterNumber, DateTime? moveOutDate, int tenantID, int userID, bool isDebuggingEnabled = false);
    }
}
