using System.Text;
using GenusPulse.Application.Auth.Commands;
using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Infrastructure.Persistence;
using GenusPulse.Infrastructure.Persistence.Repositories;
using GenusPulse.Infrastructure.Persistence.Repositories.MI;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ── Serilog ──────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/genuspulse-.log", rollingInterval: RollingInterval.Day)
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
        Title       = "Genus Pulse — Meter Installation Sync Console API",
        Version     = "v1",
        Description = "Genus Pulse · Meter Installation Sync Console\n\n" +
                      "**Login credentials (from public.users):**\n" +
                      "- Username: `admin` / `sandeep` / `mdm-qatest` / `mdm-qa`\n" +
                      "- Password: as stored in `login_password` column\n\n" +
                      "Use **POST /api/auth/login** → copy the `token` → click **Authorize** → paste `<token>`",
        Contact = new OpenApiContact { Name = "Genus Pulse Team", Email = "support@genuspulse.in" }
    });

    // Bearer auth definition
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name         = "Authorization",
        Type         = SecuritySchemeType.Http,
        Scheme       = "bearer",
        BearerFormat = "JWT",
        In           = ParameterLocation.Header,
        Description  = "Enter your JWT token (without 'Bearer ' prefix)"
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

    // Group endpoints by controller tag
    c.TagActionsBy(api => new[] { api.GroupName ?? api.ActionDescriptor.RouteValues["controller"] });
    c.DocInclusionPredicate((_, _) => true);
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

builder.Services.AddAuthorization();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

// ── MediatR ──────────────────────────────────────────────────
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssemblies(typeof(LoginCommand).Assembly));

// ── Repositories ─────────────────────────────────────────────
builder.Services.AddScoped<IUserRepository,              UserRepository>();
builder.Services.AddScoped<IRoleRepository,              RoleRepository>();
builder.Services.AddScoped<IDashboardRepository,         DashboardRepository>();
builder.Services.AddScoped<IReportRepository,            ReportRepository>();
builder.Services.AddScoped<IHealthRepository,            HealthRepository>();
builder.Services.AddScoped<IAuditRepository,             AuditRepository>();
builder.Services.AddScoped<ISchedulerRepository,         SchedulerRepository>();
builder.Services.AddScoped<IPerformanceRepository,       PerformanceRepository>();
builder.Services.AddScoped<IMeterInstallationRepository, MeterInstallationRepository>();
builder.Services.AddScoped<ICommunicationLogRepository,  CommunicationLogRepository>();

// ── DB Initializer ────────────────────────────────────────────
builder.Services.AddSingleton<DatabaseInitializer>();

var app = builder.Build();

// ── DB Init (creates assetpulse schema + MI tables + seed) ───
using (var scope = app.Services.CreateScope())
{
    var init = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await init.InitializeAsync();
}

// ── Middleware pipeline ───────────────────────────────────────
app.UseMiddleware<GenusPulse.API.Middleware.ExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Genus Pulse MI Sync Console API v1");
    c.RoutePrefix          = "swagger";
    c.DocumentTitle        = "Genus Pulse API";
    c.DefaultModelsExpandDepth(-1);
    c.DisplayRequestDuration();
    c.EnableFilter();
    c.EnableDeepLinking();
});

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/", () => Results.Redirect("/swagger")).AllowAnonymous();

Log.Information("Genus Pulse API started → http://localhost:5051/swagger");
app.Run();
