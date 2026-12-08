using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IMeterReplacementService : IBaseApplicationService
    {
        DataSet GetDetails(string modemNumber, string consumerNumber, DateTime? replacementDate);
        DataTable Search(RangeRequest request);

        DataTable GetMeterReplacementHistory(string consumerNumber, DateTime? fromDate, DateTime? toDate, string feeder, string dtr);
    }
}
