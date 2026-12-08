using Genus.MDM.ODR.Controller.Repository;
using Genus.MDM.ODR.Controller.Services;
using Genus.MDM.ODR.Controller.Services.Contracts;
using Genus.MDM.RCDC.Scheduler.Configs;
using Genus.MDM.RCDC.Scheduler.Infrastructures;
using Genus.MDM.RCDC.Scheduler.Services.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using System;
using System.Configuration;

DotNetEnv.Env.Load();

var basePath =
    Environment.GetEnvironmentVariable(
        "CONFIG_BASE_PATH");

if (string.IsNullOrWhiteSpace(basePath))
{
    basePath = AppContext.BaseDirectory;
}

Log.Logger =
    new LoggerConfiguration()
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            "logs/odr_.log",
            rollingInterval:
                RollingInterval.Day,
            retainedFileCountLimit:
                30)
        .CreateLogger();

try
{
    var builder =
        Host.CreateApplicationBuilder(args);

    builder.Configuration
        .SetBasePath(basePath)

        .AddJsonFile(
            "databaseConfig.json",
            optional: false,
            reloadOnChange: false)

        .AddJsonFile(
            "messageBrokerConfig.json",
            optional: false,
            reloadOnChange: false)

        .AddJsonFile(
            "ODRJobConfig.json",
            optional: false,
            reloadOnChange: true)

        .AddJsonFile(
         "mdasBridgeApiConfig.json",
         optional: false,
         reloadOnChange: true)


        .AddEnvironmentVariables();

    builder.Logging.ClearProviders();

    builder.Logging.AddSerilog(
        Log.Logger,
        dispose: true);

    builder.Services
        .AddOptions<ODRJobConfig>()
        .Bind(
            builder.Configuration
                .GetSection(nameof(ODRJobConfig)))
        .ValidateOnStart();

    builder.Services
        .AddOptions<DatabaseConfig>()
        .Bind(
            builder.Configuration
                .GetSection("DatabaseConfig"))
        .ValidateOnStart();

    builder.Services.AddSingleton(sp =>
        sp.GetRequiredService<
            IOptions<ODRJobConfig>>().Value);

    builder.Services.AddSingleton(sp =>
        sp.GetRequiredService<
            IOptions<DatabaseConfig>>().Value);

    /*
     * RabbitMQ / Message Broker
     */
    builder.Services
        .AddMessageBrokerServices(
            builder.Configuration);

    /*
     * DC services
     */
    builder.Services.AddScoped<
        IRcDcJobManager,
        RCDCJobManager>();

    builder.Services.AddScoped<
        IRcDcJobRepository,
        RcDcJobRepository>();

    builder.Services.AddScoped<
        IDisconnectRuleRepository,
        DisconnectRuleRepository>();

    builder.Services.AddScoped<
        IDisconnectPolicyProvider,
        DisconnectPolicyProvider>();

    builder.Services.AddScoped<
        ISyncLogRepository,
        SyncLogRepository>();

    builder.Services.AddScoped<
        MdasPublisher>();

    /*
     * Existing Quartz registration.
     *
     * Keep RC registration/business logic unchanged.
     */
    builder.Services.RegisterRcDcJobs(
        builder.Configuration);

    var app =
        builder.Build();

    Log.Information(
        "RCDC Scheduler started");

    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(
        ex,
        "RCDC Scheduler failed");
}
finally
{
    await Log.CloseAndFlushAsync();
}