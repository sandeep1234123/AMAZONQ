using System.Text;
using AssetPulse.Application.Auth.Commands;
using AssetPulse.Application.Common.Interfaces;
using AssetPulse.Infrastructure.Persistence;
using AssetPulse.Infrastructure.Persistence.Repositories;
using AssetPulse.Infrastructure.Persistence.Repositories.MI;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ── User Secrets (Development only) ──────────────────────────
if (builder.Environment.IsDevelopment())
    builder.Configuration.AddUserSecrets<Program>(optional: true);

// ── Serilog ──────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/assetpulse-.log", rollingInterval: RollingInterval.Day)
    .CreateLogger();
builder.Host.UseSerilog();

// ── Controllers ──────────────────────────────────────────────
builder.Services.AddControllers();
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
        "roles:read", "roles:manage"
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

// ── Repositories ─────────────────────────────────────────────
builder.Services.AddScoped<IUserRepository,              UserRepository>();
builder.Services.AddScoped<IRoleRepository,              RoleRepository>();
builder.Services.AddScoped<IDashboardRepository,         DashboardRepository>();
builder.Services.AddScoped<IMeterInstallationRepository, MeterInstallationRepository>();
builder.Services.AddScoped<ICommunicationLogRepository,  CommunicationLogRepository>();

// ── DB Initializer ────────────────────────────────────────────
builder.Services.AddSingleton<DatabaseInitializer>();

var app = builder.Build();

// ── DB Init ───────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var init = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await init.InitializeAsync();
}

// ── Middleware pipeline ───────────────────────────────────────
app.UseMiddleware<AssetPulse.API.Middleware.ExceptionMiddleware>();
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
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();

Log.Information("Genus Pulse API started → http://localhost:5051/swagger");
app.Run();
