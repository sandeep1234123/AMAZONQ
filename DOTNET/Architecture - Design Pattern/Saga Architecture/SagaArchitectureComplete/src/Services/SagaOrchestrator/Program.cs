using MassTransit;
using Microsoft.EntityFrameworkCore;
using SagaOrchestrator.Contract;
using SagaOrchestrator.Entity;
using SagaOrchestrator.Saga;
using Serilog;


// ------------------ CONFIGURATION ------------------
var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/saga-orchestrator-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
    .CreateLogger();

builder.Host.UseSerilog();

// Add Controllers & Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "SAGA Orchestrator", Version = "v1" });
});

// Add EF Core with PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<SagaDbContext>(options =>
{
    options.UseNpgsql(connectionString);
    options.EnableSensitiveDataLogging(builder.Configuration.GetValue<bool>("Database:EnableSensitiveDataLogging"));
    options.EnableDetailedErrors(builder.Configuration.GetValue<bool>("Database:EnableDetailedErrors"));
});

// Add MassTransit SAGA
builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderSagaStateMachine, OrderSagaState>()
     .EntityFrameworkRepository(r =>
     {
         r.ConcurrencyMode = ConcurrencyMode.Pessimistic;
         r.AddDbContext<DbContext, SagaDbContext>((provider, cfg) =>
         {
             cfg.UseNpgsql(connectionString);
         });
     });

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbit = builder.Configuration.GetSection("Messaging");
        string host = rabbit.GetValue<string>("Host") ?? "localhost";
        string vhost = rabbit.GetValue<string>("VirtualHost") ?? "/";
        string username = rabbit.GetValue<string>("Username") ?? "guest";
        string password = rabbit.GetValue<string>("Password") ?? "guest";

        cfg.Host(host, vhost, h =>
        {
            h.Username(username);
            h.Password(password);
        });

        cfg.ConfigureEndpoints(context);
    });
});

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

// ------------------ AUTO-CREATE DATABASE ------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SagaDbContext>();
    try
    {
        await db.Database.MigrateAsync();
        Log.Information("✅ SAGA Database ready!");
    }
    catch (Exception ex)
    {
        Log.Fatal(ex, "❌ Database initialization failed!");
        throw;
    }
}

// ------------------ MIDDLEWARE ------------------
if (app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Application:EnableSwagger"))
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "SAGA Orchestrator v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.MapControllers();

// ------------------ API ENDPOINTS ------------------
app.MapGet("/api/sagas", async (SagaDbContext db) =>
{
    var sagas = await db.OrderSagaStates.OrderByDescending(s => s.CreatedAt).Take(50).ToListAsync();
    return Results.Ok(sagas.Select(s => new
    {
        s.CorrelationId,
        s.CurrentState,
        s.CustomerId,
        s.TotalAmount,
        s.CreatedAt,
        s.UpdatedAt,
        s.FailureReason,
        Status = GetStatusMessage(s.CurrentState)
    }));
});

app.MapGet("/api/sagas/{orderId:guid}", async (SagaDbContext db, Guid orderId) =>
{
    var saga = await db.OrderSagaStates.FirstOrDefaultAsync(s => s.CorrelationId == orderId);
    if (saga == null) return Results.NotFound();

    return Results.Ok(new
    {
        saga.CorrelationId,
        saga.CurrentState,
        saga.CustomerId,
        saga.TotalAmount,
        saga.CreatedAt,
        saga.UpdatedAt,
        saga.FailureReason,
        Status = GetStatusMessage(saga.CurrentState)
    });
});

app.MapGet("/api/sagas/{orderId:guid}/logs", async (SagaDbContext db, Guid orderId) =>
{
    var logs = await db.SagaLogs.Where(l => l.SagaId == orderId).OrderBy(l => l.Timestamp).ToListAsync();
    return Results.Ok(logs);
});

app.MapGet("/api/dashboard", async (SagaDbContext db) =>
{
    var total = await db.OrderSagaStates.CountAsync();
    var completed = await db.OrderSagaStates.CountAsync(s => s.CurrentState == "Final");
    var active = await db.OrderSagaStates.CountAsync(s => s.CurrentState != "Final" && s.CurrentState != "Cancelled");

    return Results.Ok(new
    {
        TotalSagas = total,
        CompletedSagas = completed,
        ActiveSagas = active,
        SuccessRate = total > 0 ? (double)completed / total * 100 : 0
    });
});

app.MapPost("/api/orders", async (IBus bus, OrderSubmitted order) =>
{
    await bus.Publish(order);
    return Results.Created($"/api/sagas/{order.OrderId}", order);
});

// ------------------ HELPERS ------------------
static string GetStatusMessage(string state) => state switch
{
    "Initial" => "🟡 Order Submitted",
    "InventoryReservation" => "📦 Inventory Reserved",
    "PaymentProcessing" => "💳 Payment Processed",
    "Final" => "✅ Completed",
    "Cancelled" => "❌ Cancelled",
    _ => $"🔄 {state}"
};

// ------------------ RUN ------------------
app.Run("https://localhost:7003");
