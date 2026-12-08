using MediatR;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.AuditLogs.Handlers;

public class GetAllAuditLogsHandler : IRequestHandler<Application.AuditLogs.Queries.GetAllAuditLogsQuery, IEnumerable<AuditLog>>
{
    private readonly IUnitOfWork _uow;

    public GetAllAuditLogsHandler(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<AuditLog>> Handle(Application.AuditLogs.Queries.GetAllAuditLogsQuery request, CancellationToken cancellationToken)
    {
        return await _uow.AuditLogs.GetAllAsync();
    }
}
