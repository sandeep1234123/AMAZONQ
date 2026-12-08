using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ProductApp.Application.Interfaces;
using ProductApp.Application.Services;
using ProductApp.Common.Middleware;
using ProductApp.Infrastructure.Persistence;
using ProductApp.Infrastructure.Repositories;
using Serilog;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add Serilog
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.PostgreSQL(
        connectionString: "Host=localhost;Port=5432;Database=productmanager;Username=postgres;Password=root",
        tableName: "AppLogs",
        needAutoCreateTable: true)
    .CreateLogger();

builder.Host.UseSerilog();

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddOpenApiDocument(config =>
{
    config.Title = "ProductApp API";
    config.Version = "v1";
    config.Description = "Product Management API built with .NET 10";
});

// Add DbContext
builder.Services.AddDbContext<ProductAppDbContext>(options =>
    options.UseNpgsql("Host=localhost;Port=5432;Database=productmanager;Username=postgres;Password=root"));

// Add repositories and services
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IRoleRepository, RoleRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<ProductApp.Infrastructure.Services.DataSeedingService>();
builder.Services.AddScoped<IPasswordHasher<ProductApp.Domain.Entities.User>, PasswordHasher<ProductApp.Domain.Entities.User>>();

// Add exception handler
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Add JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("SUPER_SECRET_KEY_12345_MINIMUM_256_BITS_REQUIRED_FOR_HS256_ALGORITHM"))
    };
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:3001", "http://localhost:3002", "http://localhost:3003")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors("AllowReactApp");

// Add request logging middleware
app.UseMiddleware<RequestLoggingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/", () => "ProductApp API is running on .NET 10");
app.MapGet("/api", () => "ProductApp API v1.0 - Use /api/v1/products for products");

// Ensure database is created and seed data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ProductAppDbContext>();
    await context.Database.EnsureCreatedAsync();
    
    var seedingService = scope.ServiceProvider.GetRequiredService<ProductApp.Infrastructure.Services.DataSeedingService>();
    await seedingService.SeedDataAsync();
}

app.Run();
