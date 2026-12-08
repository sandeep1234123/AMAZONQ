using Genus.MDM.Message.Broker.Shared.Contracts;
using Genus.MDM.Message.Broker.Shared.Model.Config;
using Genus.MDM.Message.Broker.Shared.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

public static class MessageBrokerRegistration
{
    public static void AddMessageBrokerServices(this IServiceCollection services, IConfigurationManager configuration)
    {
        
        DotNetEnv.Env.Load();
        var basePath = Environment.GetEnvironmentVariable("CONFIG_BASE_PATH");
        Console.WriteLine($"Message Broker Config :: {basePath}");
        configuration.SetBasePath(basePath).AddJsonFile("messageBrokerConfig.json", optional: false, reloadOnChange: true);
        configuration.SetBasePath(basePath).AddJsonFile("mdasBridgeApiConfig.json", optional: false, reloadOnChange: true);
        configuration.SetBasePath(basePath).AddJsonFile("databaseConfig.json", optional: false, reloadOnChange: true);

        var messageBrokerConfigOptions = configuration.GetSection(nameof(MessageBrokerConfig));
        services.Configure<MessageBrokerConfig>(messageBrokerConfigOptions);
        services.Configure<MdasBridgeApiConfig>(configuration.GetSection(nameof(MdasBridgeApiConfig)));
        services.Configure<DatabaseConfig>(configuration.GetSection(nameof(DatabaseConfig)));


        // Register IMessageBroker based on the QueueType

        var queueType = messageBrokerConfigOptions[nameof(MessageBrokerConfig.QueueType)];
        switch (queueType)
        {
            case "RabbitMQ":
                services.AddSingleton<IMessageBroker, RabbitMqService>();
                break;
            case "SQS":
                services.AddSingleton<IMessageBroker, AmazonSqsService>();
                break;
            default:
                services.AddSingleton<IMessageBroker, RestApiService>();
                break;
        }
        
        services.AddSingleton<IMdasBridgeService, MdasBridgeService>();
        services.AddSingleton<IJobRepository, JobRepository>();
        // Register MessageBrokerConfig as a singleton service
        services.AddSingleton(resolver =>
        {
            // Access the configuration section through IOptions
            var options = resolver.GetRequiredService<IOptions<MessageBrokerConfig>>().Value;
            return options;  
        });

        services.AddSingleton(resolver =>
        {
            var options = resolver.GetRequiredService<IOptions<MdasBridgeApiConfig>>().Value;
            return options; 
        });

        services.AddSingleton(resolver =>
        {
            var options = resolver.GetRequiredService<IOptions<DatabaseConfig>>().Value;
            return options; 
        });
    }
}
