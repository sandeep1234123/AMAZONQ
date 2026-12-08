using Genus.Message.Broker.Model;

namespace Genus.MDM.Message.Broker.Shared.Contracts
{
    public interface IJobRepository
    {
        string GetExchangeNameByCommandCode(string commandcode);
        Task<MdasBridgeResponse> SaveMeterJob(MeterJobRequest jobRequest, string? createdby, long? jobScheduleId);
        //Task<MdasBridgeResponse> InsertMeterRCDCJob(MeterJobRequest jobRequest, string bridgeType);
        //Task<MdasBridgeResponse> InsertMeterReadJob(MeterJobRequest jobRequest, string bridgeType);
        //Task<MdasBridgeResponse> InsertMeterFirmwareJob(MeterJobRequest jobRequest, string bridgeType);
        //Task<MdasBridgeResponse> InsertMeterSettingJob(MeterJobRequest jobRequest, string bridgeType);
        Task<MdasBridgeResponse> InsertPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests, string? createdby, long? jobScheduleId);
        Task<MdasBridgeResponse> InsertTOUJob(TouJobRequest touRequest, string? createdby, long? jobScheduleId);
        Task<List<PendingDisconnectJobModel>> GetPendingDisconnectJobs();
        Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest);

        Task<MdasBridgeResponse>  SaveMeterJobList(List<MeterJobModel> meterJobs, string commandCode);
        Task<MdasBridgeResponse> InsertMeterRCDCJobList(List<MeterJobModel> meterJobs);
        Task<MdasBridgeResponse> DeleteMeterRCDCJobList(string jobId);
    }
}
