using Genus.Message.Broker.Helpers;
using Genus.Message.Broker.Model;

public interface IMessageBroker
{
    //Task CreateQueue(List<ExchangeQueueMapping> exchangeQueueMappings, string routingKey = "");
    Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest, bool isRFMeter = false
            , string? createdBy=null, long? jobScheduleId = null,bool isSaveEnabled = true, string exchangeName = "");
    Task<MdasBridgeResponse> AddBulkMeterReadJob(MeterJobRequest jobRequest, bool isRFMeter = false);
    Task<MdasBridgeResponse> AddPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests, string? createdBy = null, long? jobScheduleId = null);
    Task<MdasBridgeResponse> AddTOUJob(TouJobRequest touRequest, string? createdBy = null, long? jobScheduleId = null);
    Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest);
}
