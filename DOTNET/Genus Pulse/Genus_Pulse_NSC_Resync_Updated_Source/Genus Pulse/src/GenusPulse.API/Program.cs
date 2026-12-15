using GenusPulse.Application.Auth.Commands;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.API.Scheduling;
using GenusPulse.Infrastructure.Persistence;
using GenusPulse.Infrastructure.Persistence.Repositories;
using GenusPulse.Infrastructure.Persistence.Repositories.MI;
using GenusPulse.Infrastructure.Persistence.Repositories.Reports;
using Dapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Quartz;
using Serilog;
using System.Text;
using System.Text.Json.Serialization;
using System.Diagnostics;
using Serilog.Events;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;


var builder = WebApplication.CreateBuilder(args);

// ── Development secrets ──────────────────────────────────────
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile("secrets.json", optional: false, reloadOnChange: false);
}

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be supplied by the active configuration provider and contain at least 32 UTF-8 bytes.");
}

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (builder.Environment.IsDevelopment() && allowedOrigins.Length == 0)
{
    allowedOrigins = ["http://localhost:3000", "http://127.0.0.1:3000"];
}

var otlpEndpointSetting = builder.Configuration["OpenTelemetry:OtlpEndpoint"]
    ?? builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
Uri? otlpEndpoint = null;
if (!string.IsNullOrWhiteSpace(otlpEndpointSetting))
{
    if (!Uri.TryCreate(otlpEndpointSetting, UriKind.Absolute, out otlpEndpoint) ||
        (otlpEndpoint.Scheme != Uri.UriSchemeHttp && otlpEndpoint.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException(
            "OpenTelemetry:OtlpEndpoint must be an absolute HTTP or HTTPS URL.");
    }
}

// ── Serilog ──────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/assetpulse-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();
if (!builder.Environment.IsDevelopment() && allowedOrigins.Length == 0)
{
    Log.Warning("No CORS origins are configured. Cross-origin browser requests will be denied.");
}
if (otlpEndpoint is null)
{
    Log.Information("OpenTelemetry OTLP export is disabled because no endpoint is configured.");
}

var serviceName = builder.Configuration["OpenTelemetry:ServiceName"] ?? "genus-pulse-api";
var serviceVersion = builder.Configuration["AppVersion:ApplicationVersion"] ?? "1.0.0";
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(serviceName: serviceName, serviceVersion: serviceVersion)
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = builder.Environment.EnvironmentName
        }))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation(options => options.RecordException = true)
            .AddHttpClientInstrumentation()
            .AddSource("Npgsql");
        if (otlpEndpoint is not null)
            tracing.AddOtlpExporter(options => options.Endpoint = otlpEndpoint);
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation();
        if (otlpEndpoint is not null)
            metrics.AddOtlpExporter(options => options.Endpoint = otlpEndpoint);
    });

// ── Controllers ──────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();

// ── Swagger ──────────────────────────────────────────────────
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title   = "Genus Pulse API",
        Version = "v1",
        Description = "Use POST /api/auth/login → copy token → Authorize"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ── JWT Authentication ────────────────────────────────────────
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = builder.Configuration["Jwt:Issuer"],
            ValidAudience            = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey         = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

// ── Permission-based Authorization Policies ──────────────────
builder.Services.AddAuthorization(opts =>
{
    var permissions = new[]
    {
        "dashboard:read",
        "metertracker:read", "metertracker:export", "metertracker:execute", "consumersearch:read",
        "users:read", "users:create", "users:update", "users:deactivate",
        "roles:read", "roles:manage",
        "nsc:resync:read", "nsc:resync:execute",
        "nsc:ubs:read",
        "nsc:ubs:execute",
        "meterinventory:read",
        "meterinventory:execute",
        "reports:read",
        "reports:sync",
        "reports:schedule",
        "audit:read",
        "logs:read",
        "bulkupdate:read",
        "bulkupdate:upload",
        "bulkupdate:execute",
        "bulkupdate:rollback"
    };
    foreach (var perm in permissions)
    {
        opts.AddPolicy(perm, policy =>
            policy.RequireAssertion(ctx =>
                ctx.User.HasClaim("permission", perm) ||
                ctx.User.IsInRole("Administrator")));
    }
});

builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins)
            .WithHeaders("Authorization", "Content-Type", "X-Database-Profile", "X-Correlation-ID")
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS");
    }
}));

// ── MediatR ──────────────────────────────────────────────────
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblies(typeof(LoginCommand).Assembly));
//-------------------------------------------------------------------
DefaultTypeMap.MatchNamesWithUnderscores = true;
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(sp =>
    new DatabaseProfileCatalog(
        sp.GetRequiredService<IConfiguration>(),
        builder.Environment.IsDevelopment()));
builder.Services.AddScoped<DatabaseProfileContext>();
builder.Services.AddScoped<DatabaseConnectionFactory>();

// ── Repositories ─────────────────────────────────────────────
builder.Services.AddScoped<IUserRepository,              UserRepository>();
builder.Services.AddScoped<IRoleRepository,              RoleRepository>();
builder.Services.AddScoped<IDashboardRepository,         DashboardRepository>();
builder.Services.AddScoped<IMeterInstallationRepository, MeterInstallationRepository>();
builder.Services.AddScoped<ICommunicationLogRepository,  CommunicationLogRepository>();
builder.Services.AddScoped<INscResyncRepository, NscResyncRepository>();
builder.Services.AddScoped<INscUbsRepository, NscUbsRepository>();
builder.Services.AddScoped<IMeterInventoryRepository, MeterInventoryRepository>();
builder.Services.AddScoped<IConsumerExceptionRepository, ConsumerExceptionRepository>();
builder.Services.AddScoped<IConsumerSyncScheduleRepository, ConsumerSyncScheduleRepository>();
builder.Services.AddScoped<IBulkUpdateRepository, BulkUpdateRepository>();
builder.Services.AddHttpClient("loki", client =>
    client.Timeout = TimeSpan.FromSeconds(10));

builder.Services.AddQuartz();
builder.Services.AddQuartzHostedService(options =>
    options.WaitForJobsToComplete = true);
builder.Services.AddSingleton<ConsumerSyncScheduleManager>();
builder.Services.AddHostedService(
    serviceProvider => serviceProvider.GetRequiredService<ConsumerSyncScheduleManager>());

var app = builder.Build();

// ── Middleware pipeline ───────────────────────────────────────
app.UseMiddleware<GenusPulse.API.Middleware.RequestCorrelationMiddleware>();
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {Route} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.GetLevel = (context, _, exception) =>
        exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError
            ? LogEventLevel.Error
            : context.Response.StatusCode >= StatusCodes.Status400BadRequest
                ? LogEventLevel.Warning
                : LogEventLevel.Information;
    options.EnrichDiagnosticContext = (diagnosticContext, context) =>
    {
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
        diagnosticContext.Set("Route", route);
        diagnosticContext.Set("RequestPath", route);
        diagnosticContext.Set("RequestId", context.TraceIdentifier);
        if (Activity.Current is { } activity)
            diagnosticContext.Set("TraceId", activity.TraceId.ToString());
    };
});
app.UseMiddleware<GenusPulse.API.Middleware.ExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Genus Pulse API v1");
    c.RoutePrefix = "swagger";
    c.DefaultModelsExpandDepth(-1);
    c.DisplayRequestDuration();
});

app.UseCors();
app.UseAuthentication();
app.UseMiddleware<GenusPulse.API.Middleware.DatabaseProfileMiddleware>();
app.UseMiddleware<GenusPulse.API.Middleware.RequestAuditMiddleware>();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();

Log.Information("Genus Pulse API started at {Urls}", string.Join(", ", app.Urls));
app.Run();
