using Domain.Entities;

namespace Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<Consumer> Consumers { get; }
    IRepository<Meter> Meters { get; }
    IRepository<MeterInstallation> MeterInstallations { get; }
    IRepository<AuditLog> AuditLogs { get; }
    IRepository<Notification> Notifications { get; }
    
    Task<int> CompleteAsync();
}
