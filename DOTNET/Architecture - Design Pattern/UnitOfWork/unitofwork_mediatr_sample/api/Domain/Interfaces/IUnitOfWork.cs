namespace Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<Domain.Entities.AuditLog> AuditLogs { get; }
    Task<int> CompleteAsync();
}
