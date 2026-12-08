using Genus.Message.Broker.Model;
using Microsoft.AspNetCore.Http;

namespace Genus.MDM.Message.Broker.Shared.Contracts
{
    public interface IMdasBridgeService 
    {
        Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest, bool isRFMeter = false, string? createdby = null, string? clientname = null);
        Task<MdasBridgeResponse> AddPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests);
        Task<MdasBridgeResponse> AddTOUJob(TouJobRequest touRequest); 
        Task<MdasBridgeResponse> CheckJobRequestStatus(MeterJobStatusRequest meterJobStatusRequest);
        Task<MdasBridgeResponse> GetCompletedJobCount(MeterJobStatusRequest meterJobStatusRequest);
        Task<MdasBridgeResponse> CallMDASBridgeAPIFileUpload(string fullUrl, IFormFile file);
        Task<MdasBridgeRCDCRefreshResponse> RefreshRCDCJobStatus(MeterJobStatusRequest meterJobStatusRequest);
        Task<MdasBridgeRCDCRefreshResponse> CallMDASBridgeAPIToRefreshRCDCJobStatus(string fullUrl, string payload);
    }
}
