using Genus.MDM.Message.Broker.Shared.Contracts;
using Genus.MDM.Message.Broker.Shared.Model.Config;
using Genus.Message.Broker.Helpers;
using Genus.Message.Broker.Model;
using Microsoft.Extensions.Logging;

namespace Genus.MDM.Message.Broker.Shared.Services
{
    public class RestApiService : IMessageBroker
    {
        private MdasBridgeApiConfig _mdasBridgeConfig;
        private readonly ILogger<RestApiService> _logger;
        private IMdasBridgeService _mdasBridgeService;
        private IJobRepository _jobRepository;
        public RestApiService(MdasBridgeApiConfig mdasBridgeConfig
            , ILogger<RestApiService> logger,
                IJobRepository jobRepository, IMdasBridgeService mdasBridgeService)
        {
            _mdasBridgeConfig = mdasBridgeConfig;
            _logger = logger;
            _jobRepository = jobRepository;
            _mdasBridgeService = mdasBridgeService;
        }

        public async Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest, bool isRFMeter = false
            , string? createdby = null, long? jobScheduleId = null, bool isSaveEnabled = true, string exchangeName = "")
        {
            var response = await _mdasBridgeService.AddMeterJob(jobRequest, isRFMeter, createdby);
            if (jobRequest.priority == 0 && isSaveEnabled)
            {
                await _jobRepository.SaveMeterJob(jobRequest, createdby, jobScheduleId);
            }

            return response;
        }

        public async Task<MdasBridgeResponse> AddBulkMeterReadJob(MeterJobRequest jobRequest, bool isRFMeter = false)
        {
            var response = await _mdasBridgeService.AddMeterJob(jobRequest, isRFMeter);
            return response;
        }

        public async Task<MdasBridgeResponse> AddPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests, string? createdby = null, long? jobScheduleId = null)
        {
            var response = await _mdasBridgeService.AddPrepaidParameterJob(prepaidParameterRequests);
            if (response.StatusCode == 200)
                await _jobRepository.InsertPrepaidParameterJob(prepaidParameterRequests, createdby, jobScheduleId);
            return response;
        }

        public async Task<MdasBridgeResponse> AddTOUJob(TouJobRequest touRequest, string? createdby = null, long? jobScheduleId = null)
        {
            var response = await _mdasBridgeService.AddTOUJob(touRequest);
            if(response.StatusCode == 200)
                await _jobRepository.InsertTOUJob(touRequest, createdby, jobScheduleId);
            return response;
        }

        public Task CreateQueue(List<ExchangeQueueMapping> exchangeQueueMappings, string routingKey = "")
        {
            throw new NotImplementedException();
        }

        public Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest)
        {
            throw new NotImplementedException();
        }
    }
}
