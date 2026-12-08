using Amazon.SQS;
using Amazon.SQS.Model;
using Genus.Message.Broker.Helpers;
using Genus.Message.Broker.Model;

public class AmazonSqsService : IMessageBroker
{
    private IAmazonSQS _sqsClient;

    public AmazonSqsService(IAmazonSQS sqsClient)
    {
        _sqsClient = sqsClient;
    }

    public Task<MdasBridgeResponse> AddBulkMeterReadJob(MeterJobRequest jobRequest, bool isRFMeter = false)
    {
        throw new NotImplementedException();
    }

    public Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest, bool isRFMeter = false, string? createdBy = null, long? jobScheduleId = null, bool isSaveEnabled = true)
    {
        throw new NotImplementedException();
    }

    public Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest, bool isRFMeter = false, string? createdBy = null, long? jobScheduleId = null, bool isSaveEnabled = true, string exchangeName = "")
    {
        throw new NotImplementedException();
    }

    public Task<MdasBridgeResponse> AddPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests, string? createdBy = null, long? jobScheduleId = null)
    {
        throw new NotImplementedException();
    }

    public Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest)
    {
        throw new NotImplementedException();
    }

    public Task<MdasBridgeResponse> AddTOUJob(TouJobRequest touRequest, string? createdBy = null, long? jobScheduleId = null)
    {
        throw new NotImplementedException();
    }

    public Task CreateQueue(List<ExchangeQueueMapping> exchangeQueueMappings, string routingKey = "")
    {
        throw new NotImplementedException();
    }

    public async Task PublishAsync(object message, string queueName)
    {
        var sendMessageRequest = new SendMessageRequest
        {
            QueueUrl = queueName,
            MessageBody = message.ToString()
        };
        await _sqsClient.SendMessageAsync(sendMessageRequest);
    }

    public Task PublishMessageAsync<T>(T message)
    {
        throw new NotImplementedException();
    }

    public Task PublishMessageAsync(object message)
    {
        throw new NotImplementedException();
    }

    public async Task<T> SubscribeAsync<T>(string queueName)
    {
        var receiveMessageRequest = new ReceiveMessageRequest
        {
            QueueUrl = queueName,
            MaxNumberOfMessages = 1
        };
        var response = await _sqsClient.ReceiveMessageAsync(receiveMessageRequest);
        if (response.Messages.Count > 0)
        {
            var message = response.Messages[0];
            await _sqsClient.DeleteMessageAsync(queueName, message.ReceiptHandle);
            return await Task.FromResult((T)(object)message.Body);
        }
        return await Task.FromResult(default(T));
    }
}
