using Serilog;
using SagaOrchestrator.Entity; // your DbContext & entities

namespace SagaOrchestrator.Saga
{
    public static class SagaLogger
    {
        public static async Task LogAsync(SagaDbContext db, Guid sagaId, string evt, string? message = null)
        {
            db.SagaLogs.Add(new SagaLog
            {
                SagaId = sagaId,
                Event = evt,
                Message = message,
                Timestamp = DateTime.UtcNow
            });

            await db.SaveChangesAsync();

            Log.Information("[{SagaId}] {Event} - {Message}", sagaId, evt, message);
        }
    }
}
