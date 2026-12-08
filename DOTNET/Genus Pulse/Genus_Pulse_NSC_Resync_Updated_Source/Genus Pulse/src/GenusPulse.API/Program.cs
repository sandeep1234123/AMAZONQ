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

// ── Serilog ──────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/assetpulse-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();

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
        "metertracker:read", "metertracker:export", "consumersearch:read",
        "users:read", "users:create", "users:update", "users:deactivate",
        "roles:read", "roles:manage",
        "nsc:resync:read", "nsc:resync:execute",
        "nsc:ubs:read",
        "nsc:ubs:execute",
        "meterinventory:read",
        "meterinventory:execute",
        "reports:read",
        "reports:sync",
        "reports:schedule"
    };
    foreach (var perm in permissions)
    {
        opts.AddPolicy(perm, policy =>
            policy.RequireAssertion(ctx =>
                ctx.User.HasClaim("permission", perm) ||
                ctx.User.IsInRole("Administrator")));
    }
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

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

builder.Services.AddQuartz();
builder.Services.AddQuartzHostedService(options =>
    options.WaitForJobsToComplete = true);
builder.Services.AddSingleton<ConsumerSyncScheduleManager>();
builder.Services.AddHostedService(
    serviceProvider => serviceProvider.GetRequiredService<ConsumerSyncScheduleManager>());

// ── DB Initializer ────────────────────────────────────────────
builder.Services.AddSingleton<DatabaseInitializer>();

var app = builder.Build();

// ── Middleware pipeline ───────────────────────────────────────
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
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();

Log.Information("Genus Pulse API started at {Urls}", string.Join(", ", app.Urls));
app.Run();
