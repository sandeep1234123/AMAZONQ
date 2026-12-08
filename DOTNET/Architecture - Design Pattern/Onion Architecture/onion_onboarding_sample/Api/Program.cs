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
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var conn = builder.Configuration.GetConnectionString("DefaultConnection");

    var dsBuilder = new NpgsqlDataSourceBuilder(conn);

    if (builder.Configuration.GetValue<bool>("AppSettings:EnableDynamicJson"))
        dsBuilder.EnableDynamicJson();

    var dataSource = dsBuilder.Build();
    options.UseNpgsql(dataSource);
});

// Repository
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// MediatR
builder.Services.AddMediatR(
    typeof(CreateCustomerCommand).Assembly
);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Build
var app = builder.Build();

// ----------------------
// Auto-create EF tables + AuditLogs table
// ----------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    await db.Database.ExecuteSqlRawAsync(
        @"CREATE TABLE IF NOT EXISTS ""AuditLogs"" (
            ""Id"" uuid PRIMARY KEY,
            ""UserId"" text NOT NULL,
            ""TableName"" text NOT NULL,
            ""Action"" text NOT NULL,
            ""KeyValues"" jsonb,
            ""OldValues"" jsonb,
            ""NewValues"" jsonb,
            ""Timestamp"" timestamptz NOT NULL DEFAULT NOW()
        );"
    );
}

// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseSerilogRequestLogging();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
