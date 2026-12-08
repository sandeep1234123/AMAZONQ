using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Shared.Infrastructure.Database;
using HealthChecks.NpgSql;
using HealthChecks.RabbitMQ;

namespace Shared.Infrastructure.Configuration;

/// <summary>
/// Extension methods for configuring common infrastructure services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds PostgreSQL database context with common configuration
    /// </summary>
    public static IServiceCollection AddPostgreSqlDatabase<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection")
        where TContext : BaseDbContext
    {
        var connectionString = configuration.GetConnectionString(connectionStringName);
        
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException($"Connection string '{connectionStringName}' not found.");
        }

        services.AddDbContext<TContext>(options =>
        {
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromSeconds(30),
                    errorCodesToAdd: null);
            });

            var databaseOptions = configuration.GetSection(DatabaseOptions.SectionName)
                .Get<DatabaseOptions>() ?? new DatabaseOptions();

            if (databaseOptions.EnableSensitiveDataLogging)
            {
                options.EnableSensitiveDataLogging();
            }

            if (databaseOptions.EnableDetailedErrors)
            {
                options.EnableDetailedErrors();
            }
        });

        return services;
    }

    /// <summary>
    /// Adds Serilog logging configuration
    /// </summary>
    public static IServiceCollection AddSerilogLogging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(configuration)
            .Enrich.WithProperty("Service", GetServiceName())
            .CreateLogger();

        services.AddLogging(builder =>
        {
            builder.ClearProviders();
            builder.AddSerilog();
        });

        return services;
    }

    /// <summary>
    /// Adds health checks for common infrastructure components
    /// </summary>
    public static IServiceCollection AddInfrastructureHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddNpgSql(configuration.GetConnectionString("DefaultConnection")!)
            .AddRabbitMQ(rabbitConnectionString: BuildRabbitMqConnectionString(configuration));

        return services;
    }

    private static string GetServiceName()
    {
        return System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Unknown";
    }

    private static string BuildRabbitMqConnectionString(IConfiguration configuration)
    {
        var messagingSection = configuration.GetSection("Messaging");
        var host = messagingSection["Host"] ?? "localhost";
        var port = messagingSection["Port"] ?? "5672";
        var username = messagingSection["Username"] ?? "guest";
        var password = messagingSection["Password"] ?? "guest";
        var virtualHost = messagingSection["VirtualHost"] ?? "/";

        return $"amqp://{username}:{password}@{host}:{port}{virtualHost}";
    }
}

/// <summary>
/// Application configuration options
/// </summary>
public class ApplicationOptions
{
    public const string SectionName = "Application";
    
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = "1.0.0";
    public string Environment { get; set; } = "Development";
    public bool EnableSwagger { get; set; } = true;
    public bool EnableHealthChecks { get; set; } = true;
}