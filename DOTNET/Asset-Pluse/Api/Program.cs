using Application.Commands;
using Application.Validators;
using Domain.Interfaces;
using FluentValidation;
using FluentValidation.AspNetCore;
using Infrastructure.Data;
using Infrastructure.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Npgsql;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ----------------------
// Load Serilog from appsettings.json
// ----------------------
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Host.UseSerilog();

// ----------------------
// Services
// ----------------------
builder.Services.AddControllers();

builder.Services
    .AddFluentValidationAutoValidation()
    .AddFluentValidationClientsideAdapters();

builder.Services.AddValidatorsFromAssembly(typeof(CreateCustomerDtoValidator).Assembly);

// ----------------------
// PostgreSQL DbContext with appsetting toggle
// ----------------------
//builder.Services.AddDbContext<AppDbContext>(options =>
//{
//    var conn = builder.Configuration.GetConnectionString("DefaultConnection");

//    var dsBuilder = new NpgsqlDataSourceBuilder(conn);

//    if (builder.Configuration.GetValue<bool>("AppSettings:EnableDynamicJson"))
//        dsBuilder.EnableDynamicJson();

//    var dataSource = dsBuilder.Build();
//    options.UseNpgsql(dataSource);
//});

// Build Npgsql DataSource ONCE (Singleton)
var conn = builder.Configuration.GetConnectionString("DefaultConnection");
var dsBuilder = new NpgsqlDataSourceBuilder(conn);

if (builder.Configuration.GetValue<bool>("AppSettings:EnableDynamicJson"))
    dsBuilder.EnableDynamicJson();

var dataSource = dsBuilder.Build();

// Register Singleton
builder.Services.AddSingleton(dataSource);

//Now register DbContext:
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var ds = sp.GetRequiredService<NpgsqlDataSource>();
    options.UseNpgsql(ds);
});


// Repository
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IMCOReportRepository, McoReportRepository>();

// MediatR
builder.Services.AddMediatR(
    typeof(CreateCustomerCommand).Assembly
);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// ----------------------
// CORS (Allow WebUI)
// ----------------------
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWebUI", policy =>
    {
        policy.WithOrigins("https://localhost:7100", "http://localhost:7100")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Build
var app = builder.Build();

// ----------------------
// Auto-create EF tables + AuditLogs table
// ----------------------
//using (var scope = app.Services.CreateScope())
//{
//    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
//    db.Database.EnsureCreated();

//    await db.Database.ExecuteSqlRawAsync(
//        @"CREATE TABLE IF NOT EXISTS ""AuditLogs"" (
//            ""Id"" uuid PRIMARY KEY,
//            ""UserId"" text NOT NULL,
//            ""TableName"" text NOT NULL,
//            ""Action"" text NOT NULL,
//            ""KeyValues"" jsonb,
//            ""OldValues"" jsonb,
//            ""NewValues"" jsonb,
//            ""Timestamp"" timestamptz NOT NULL DEFAULT NOW()
//        );"
//    );
//}

// Middleware or  Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();

// CORS
app.UseCors("AllowWebUI");

app.UseAuthorization();

app.MapControllers();

app.Run();