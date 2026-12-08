using FluentValidation;
using ProductManager.API.Extensions;
using ProductManager.API.Middleware;
using ProductManager.Application.Mappings;
using ProductManager.Application.Services;
using ProductManager.Application.Validators;
using ProductManager.Infrastructure.Extensions;
using Serilog;
using System.Reflection;

// Configure Serilog for structured logging (.NET 10 feature)
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/log-.txt", rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add Serilog
    builder.Host.UseSerilog();

    // Add services to the container
    builder.Services.AddEndpointsApiExplorer();
    
    // Add OpenAPI and Swagger
    builder.Services.AddSwaggerGen();

    // Add CORS
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowReactApp", policy =>
        {
            policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // Add Infrastructure services
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
        ?? "Host=localhost;Port=5432;Database=amazondemo;Username=postgres;Password=root";
    
    builder.Services.AddInfrastructure(connectionString);

    // Add Application services
    builder.Services.AddScoped<IProductService, ProductService>();

    // Add AutoMapper
    builder.Services.AddAutoMapper(typeof(ProductMappingProfile));

    // Add FluentValidation
    builder.Services.AddValidatorsFromAssemblyContaining<CreateProductValidator>();

    // Add custom services
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    var app = builder.Build();

    // Configure the HTTP request pipeline
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // Use exception handling
    app.UseExceptionHandler();

    // Use HTTPS redirection
    app.UseHttpsRedirection();

    // Use CORS
    app.UseCors("AllowReactApp");

    // Use Serilog request logging
    app.UseSerilogRequestLogging();

    // Map endpoints using .NET 10 Minimal APIs with route groups
    app.MapProductEndpoints();

    // Migrate database on startup
    await app.Services.MigrateDatabase();

    Log.Information("Starting ProductManager API");
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}