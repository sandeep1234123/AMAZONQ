using System.Text;
using Genus.MDM.Message.Broker.Shared.Contracts;
using Genus.Message.Broker.Helpers;
using Genus.Message.Broker.Model;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using RabbitMQ.Client;
using Sprache;

public class RabbitMqService : IMessageBroker
{
    private IConnection _connection;
    private IChannel _channel;
    private MessageBrokerConfig _config;
    private readonly ILogger<RabbitMqService> _logger;
    private IMdasBridgeService _mdasBridgeService;
    private readonly IJobRepository _jobRepository;


    public RabbitMqService(MessageBrokerConfig config
        , ILogger<RabbitMqService> logger
        , IMdasBridgeService mdasBridgeService
        , IJobRepository jobRepository)
    {
        _config = config;
        _logger = logger;
        _mdasBridgeService = mdasBridgeService;
        _jobRepository = jobRepository;
        Configure().GetAwaiter().GetResult();
    }

    private async Task CreateConnection()
    {
        var factory = new ConnectionFactory()
        {
            HostName = _config.RabbitMq.HostName,
            Port = _config.RabbitMq.Port,
            UserName = _config.RabbitMq.UserName,
            Password = _config.RabbitMq.Password,
            RequestedHeartbeat = TimeSpan.FromMinutes(5),
            AutomaticRecoveryEnabled = true,
            TopologyRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        };
        _connection =  await factory.CreateConnectionAsync();
    }

    private async Task CreateChannel()
    {
        _channel = await _connection.CreateChannelAsync();
    }
    private async Task Configure()
    {
        CreateConnection().GetAwaiter().GetResult();
        CreateChannel().GetAwaiter().GetResult();
        //var factory = new ConnectionFactory() { HostName = _config.RabbitMq.HostName,Port = _config.RabbitMq.Port,
        //    UserName = _config.RabbitMq.UserName,
        //    Password = _config.RabbitMq.Password,
        //    RequestedHeartbeat = TimeSpan.FromMinutes(5),
        //    AutomaticRecoveryEnabled = true,
        //    TopologyRecoveryEnabled = true,
        //    NetworkRecoveryInterval = TimeSpan.FromSeconds(10)
        //};
        //_connection = await factory.CreateConnectionAsync();
        //_channel = await _connection.CreateChannelAsync();

        var exchangeQueueMappings = RabbitMQHelper.GetExchangeQueueMappings();
        foreach (var mapping in exchangeQueueMappings)
        {
            // Declare the exchange
            // await _channel.ExchangeDeclareAsync(exchange: mapping.Exchange, type: ExchangeType.Fanout, durable:true,autoDelete:false);
            await _channel.ExchangeDeclareAsync(exchange: mapping.Exchange, type: ExchangeType.Fanout);

            foreach (var queue in mapping.Queues)
            {
                // Declare each queue
                await _channel.QueueDeclareAsync(queue: queue, durable: true, exclusive: false, autoDelete: false, arguments: null);

                // Bind queue to the exchange
                await _channel.QueueBindAsync(queue: queue, exchange: mapping.Exchange, routingKey: "");
            }
        }

        var discomSpecificExchangeQueueMappings = RabbitMQHelper.GetDiscomSpecificExchangeQueueMappings(_config.Discom ?? "");

        foreach (var mapping in discomSpecificExchangeQueueMappings)
        {
            //await _channel.ExchangeDeclareAsync(exchange: mapping.Exchange, type: ExchangeType.Fanout, durable: true, autoDelete: false);
            await _channel.ExchangeDeclareAsync(exchange: mapping.Exchange, type: ExchangeType.Fanout);
            foreach (var queue in mapping.Queues)
            {
                await _channel.QueueDeclareAsync(queue: queue, durable: true, exclusive: false, autoDelete: false, arguments: null);

                await _channel.QueueBindAsync(queue: queue, exchange: mapping.Exchange, routingKey: "");
            }
        }
    }

    

    public async Task<MdasBridgeResponse> AddMeterJob(MeterJobRequest jobRequest
        , bool isRFMeter = false
        , string? createdby = null
        , long? jobScheduleId = null
        , bool isSaveEnabled = true, string exchangeName = "")
    {
        switch (jobRequest.priority)
        {
            case 1:
            case 2:
                return await _mdasBridgeService.AddMeterJob(jobRequest,isRFMeter);
        }
        MdasBridgeResponse response = new MdasBridgeResponse();
        try
        {
            //if(_config.QueueType == "BridgeAPI")
            if(string.IsNullOrEmpty(exchangeName))
                 exchangeName = _jobRepository.GetExchangeNameByCommandCode(jobRequest.commandcode);

            // Publish the jobRequest to the  exchange
            var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(jobRequest));

            var properties = new BasicProperties
            {
                Persistent = true,  // Ensures message durability
                DeliveryMode = DeliveryModes.Persistent,   // 1 = Non-persistent, 2 = Persistent
                //ContentType = "application/json",
                Headers = new Dictionary<string, object>
                {
                    { "version", "1.0.0" }
                }
            };

            if (_connection == null || !_connection.IsOpen)
            {
                CreateConnection().GetAwaiter().GetResult();
            }

            if (_channel == null || !_channel.IsOpen)
            {
                CreateChannel().GetAwaiter().GetResult();
            }

            await _channel.BasicPublishAsync(exchange: exchangeName
                , routingKey: ""
               // , mandatory: false
               //, basicProperties:properties
                , body: body);

            if (isSaveEnabled)
            {
                response = await _jobRepository.SaveMeterJob(jobRequest, createdby, jobScheduleId);
            }
            else
            {
                response.StatusCode = 200;
                response.Message = "";
                return response;

            }
            //response.StatusCode = 201;
            //response.Message = "success";

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error publishing message to RabbitMQ : {jobRequest.jobid}");
            response.StatusCode = 500;
            response.Message = "error";
            return response;
        }
    }


    public async Task<MdasBridgeResponse> AddPriority0MeterJob(List<MeterJobModel> meterJobs
        , string commandCode,string exchangeName = "")
    {
       
        MdasBridgeResponse response = new MdasBridgeResponse();
        try
        {
            if (meterJobs.Count == 0)
            {
                response.StatusCode = 404;
                response.Message = "No Records";
                return response;
            }

            //if(_config.QueueType == "BridgeAPI")
            if (string.IsNullOrEmpty(exchangeName))
                exchangeName = _jobRepository.GetExchangeNameByCommandCode(commandCode);

            // Publish the jobRequest to the  exchange
            

            var firstJob = meterJobs.Where(x=>x.commandcode == commandCode).First();

            var applicableJobs = meterJobs.Where(x=>x.jobid == firstJob.jobid && x.commandcode == commandCode).ToList();

            var applicableMeters = applicableJobs.Select(x => x.meterid).ToArray();
            MeterJobRequest jobRequest = new MeterJobRequest();
            jobRequest.meters = applicableMeters;
            jobRequest.commandcode = commandCode;
            jobRequest.payload = firstJob.payload;
            jobRequest.timeoutdate = firstJob.timeoutdate;
            jobRequest.clientid = firstJob.clientid;
            jobRequest.jobid = firstJob.jobid;
            jobRequest.callbackurl = firstJob.callbackurl;
            jobRequest.priority = 0;

            var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(jobRequest));

            var properties = new BasicProperties
            {
                Persistent = true,  // Ensures message durability
                DeliveryMode = DeliveryModes.Persistent,   // 1 = Non-persistent, 2 = Persistent
                //ContentType = "application/json",
                Headers = new Dictionary<string, object>
                {
                    { "version", "1.0.0" }
                }
            };
            await _channel.BasicPublishAsync(exchange: exchangeName
                , routingKey: ""
                // , mandatory: false
                //, basicProperties:properties
                , body: body);

            response = await _jobRepository.SaveMeterJobList(applicableJobs, commandCode);
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error publishing message to RabbitMQ : {commandCode}");
            response.StatusCode = 500;
            response.Message = "error";
            return response;
        }
    }

    public async Task<MdasBridgeResponse> AddBulkMeterReadJob(MeterJobRequest jobRequest
        , bool isRFMeter = false)
    {
        switch (jobRequest.priority)
        {
            case 1:
            case 2:
            case 61:
                return await _mdasBridgeService.AddMeterJob(jobRequest, isRFMeter);
        }
        MdasBridgeResponse response = new MdasBridgeResponse();
        try
        {
            //if(_config.QueueType == "BridgeAPI")
            //string exchangeName = _jobRepository.GetExchangeNameByCommandCode(jobRequest.commandcode);

            // Publish the jobRequest to the  exchange
            var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(jobRequest));
            await _channel.BasicPublishAsync(exchange: RabbitMQHelper.BULK_ODR_CREATE_EXCHANGE, routingKey: "", body: body);

            response.StatusCode = 201;
            response.Message = "success";

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error publishing message to RabbitMQ : {jobRequest.jobid}");
            response.StatusCode = 500;
            response.Message = "error";
            return response;
        }
    }
    public async Task<MdasBridgeResponse> AddPrepaidParameterJob(List<PrepaidParameterRequest> prepaidParameterRequests, string? createdby = null, long? jobScheduleId = null)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();

        
        try
        {
            // Publish the jobRequest to the fanout exchange
            var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(prepaidParameterRequests));
            await _channel.BasicPublishAsync(exchange: RabbitMQHelper.PREPAID_PARAMETERS_CREATE_EXCHANGE, routingKey: "", body: body);
            //response = await _jobRepository.InsertPrepaidParameterJob(prepaidParameterRequests, createdby, jobScheduleId);
            response.StatusCode = 201;
            response.Message = prepaidParameterRequests.Count().ToString();
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error publishing message to RabbitMQ : {prepaidParameterRequests.Count}");
            response.StatusCode = 500;
            response.Message = "error";
            return response;
        }
    }

    public async Task<MdasBridgeResponse> AddTOUJob(TouJobRequest touRequest, string? createdby = null, long? jobScheduleId = null)
    {
        MdasBridgeResponse response = new MdasBridgeResponse();

        var body = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(touRequest));
        try
        {
            // Publish the jobRequest to the fanout exchange
            await _channel.BasicPublishAsync(exchange: RabbitMQHelper.TOU_CREATE_EXCHANGE, routingKey: "", body: body);
            response = await _jobRepository.InsertTOUJob(touRequest, createdby, jobScheduleId);
            //response.StatusCode = 201;
            //response.Message = "success";

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error publishing message to RabbitMQ : {touRequest.jobid}");
            response.StatusCode = 500;
            response.Message = "error";
            return response;
        }
    }

    public async Task<MdasBridgeResponse> AddRCDCJob(MeterRCDCJobModel jobRequest)
    {
        return await _jobRepository.AddRCDCJob(jobRequest);
    }
}
