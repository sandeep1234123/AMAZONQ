using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Shared.Infrastructure.Messaging;

/// <summary>
/// MassTransit configuration for RabbitMQ
/// Provides consistent messaging setup across all services
/// </summary>
public static class MassTransitConfiguration
{
    public static IServiceCollection AddMassTransitWithRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator>? configureConsumers = null)
    {
        var messagingOptions = configuration.GetSection(MessagingOptions.SectionName)
            .Get<MessagingOptions>() ?? new MessagingOptions();

        services.AddMassTransit(x =>
        {
            // Configure consumers if provided
            configureConsumers?.Invoke(x);

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(messagingOptions.Host, messagingOptions.VirtualHost, h =>
                {
                    h.Username(messagingOptions.Username);
                    h.Password(messagingOptions.Password);
                });

                // Configure retry policy
                cfg.UseMessageRetry(r => r.Exponential(
                    retryLimit: messagingOptions.RetryLimit,
                    minInterval: TimeSpan.FromSeconds(messagingOptions.MinRetryInterval),
                    maxInterval: TimeSpan.FromMinutes(messagingOptions.MaxRetryInterval),
                    intervalDelta: TimeSpan.FromSeconds(messagingOptions.RetryIntervalDelta)));

                // Configure circuit breaker
                cfg.UseCircuitBreaker(cb =>
                {
                    cb.TrackingPeriod = TimeSpan.FromMinutes(1);
                    cb.TripThreshold = 15;
                    cb.ActiveThreshold = 10;
                    cb.ResetInterval = TimeSpan.FromMinutes(5);
                });

                // Configure rate limiting
                cfg.UseRateLimit(messagingOptions.RateLimit, TimeSpan.FromSeconds(1));

                // Configure endpoints
                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}

/// <summary>
/// Messaging configuration options
/// </summary>
public class MessagingOptions
{
    public const string SectionName = "Messaging";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string VirtualHost { get; set; } = "/";
    public string Username { get; set; } = "guest";
    public string Password { get; set; } = "guest";
    
    // Retry configuration
    public int RetryLimit { get; set; } = 3;
    public int MinRetryInterval { get; set; } = 1; // seconds
    public int MaxRetryInterval { get; set; } = 5; // minutes
    public int RetryIntervalDelta { get; set; } = 2; // seconds
    
    // Rate limiting
    public int RateLimit { get; set; } = 100; // messages per second
}

/// <summary>
/// Base consumer class with common functionality
/// </summary>
public abstract class BaseConsumer<T> : IConsumer<T> where T : class
{
    protected readonly ILogger Logger;

    protected BaseConsumer(ILogger logger)
    {
        Logger = logger;
    }

    public async Task Consume(ConsumeContext<T> context)
    {
        var correlationId = context.CorrelationId?.ToString() ?? "N/A";
        var messageType = typeof(T).Name;

        Logger.LogInformation("Processing {MessageType} with CorrelationId: {CorrelationId}", 
            messageType, correlationId);

        try
        {
            await ProcessMessage(context);
            
            Logger.LogInformation("Successfully processed {MessageType} with CorrelationId: {CorrelationId}", 
                messageType, correlationId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error processing {MessageType} with CorrelationId: {CorrelationId}", 
                messageType, correlationId);
            throw;
        }
    }

    protected abstract Task ProcessMessage(ConsumeContext<T> context);
}