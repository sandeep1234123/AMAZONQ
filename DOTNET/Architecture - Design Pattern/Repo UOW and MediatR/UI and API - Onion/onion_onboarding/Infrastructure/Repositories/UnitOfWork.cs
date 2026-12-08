using Domain.Entities;
using Domain.Interfaces;
using Infrastructure.Data;

namespace Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;
    private IRepository<Consumer>? _consumers;
    private IRepository<Meter>? _meters;
    private IRepository<MeterInstallation>? _meterInstallations;
    private IRepository<AuditLog>? _auditLogs;
    private IRepository<Notification>? _notifications;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public IRepository<Consumer> Consumers => _consumers ??= new Repository<Consumer>(_context);
    public IRepository<Meter> Meters => _meters ??= new Repository<Meter>(_context);
    public IRepository<MeterInstallation> MeterInstallations => _meterInstallations ??= new Repository<MeterInstallation>(_context);
    public IRepository<AuditLog> AuditLogs => _auditLogs ??= new Repository<AuditLog>(_context);
    public IRepository<Notification> Notifications => _notifications ??= new Repository<Notification>(_context);

    public async Task<int> CompleteAsync() => await _context.SaveChangesAsync();

    public void Dispose() => _context.Dispose();
}
