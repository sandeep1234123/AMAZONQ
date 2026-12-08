public class MessageBrokerConfig
{
    public string QueueType { get; set; }
    public string Discom { get; set; }
    public bool IsProducer { get; set; }
    public bool IsConsumer { get; set; }
    public RabbitMqConfig RabbitMq { get; set; }
    public AmazonSqsSettings AmazonSqs { get; set; }
}

public class RabbitMqConfig
{
    public string HostName { get; set; }
    public int Port { get; set; }
    public string UserName { get; set; }
    public string Password { get; set; }
}

public class AmazonSqsSettings
{
    public string QueueUrl { get; set; }
}


