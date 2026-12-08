using MediatR;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.AuditLogs.Handlers;

public class CreateAuditLogHandler : IRequestHandler<Application.AuditLogs.Commands.CreateAuditLogCommand, AuditLog>
{
    private readonly IUnitOfWork _uow;

    public CreateAuditLogHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<AuditLog> Handle(Application.AuditLogs.Commands.CreateAuditLogCommand request, CancellationToken cancellationToken)
    {
        var log = new AuditLog
        {
            TableName = request.TableName,
            Action = request.Action,
            UserId = request.UserId,
            Details = request.Details,
            Timestamp = DateTime.UtcNow
        };

        await _uow.AuditLogs.AddAsync(log);
        await _uow.CompleteAsync();

        return log;
    }
}
