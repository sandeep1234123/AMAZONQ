using System;
using System.Data;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using Providers.Repository.Data.DTOs.Request;

namespace BusinessIntelligence.Interface
{
    public interface IMoveOutService : IBaseApplicationService
    {
        DataSet GetMoveOutMeterDetails(string meterNumber, string consumerNumber, DateTime? moveOutDate);
        DataTable SearchMoveOutMeter(RangeRequest request);
    }
}
