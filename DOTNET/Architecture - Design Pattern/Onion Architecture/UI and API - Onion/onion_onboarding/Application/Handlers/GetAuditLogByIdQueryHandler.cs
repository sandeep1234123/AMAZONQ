

using Application.DTOs;
using Domain.Interfaces;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Handlers;

public class GetAuditLogByIdQueryHandler : IRequestHandler<GetAuditLogByIdQuery, AuditLogDto?>
{
    private readonly IAuditLogRepository _repo;

    public GetAuditLogByIdQueryHandler(IAuditLogRepository repo)
    {
        _repo = repo;
    }

    public async Task<AuditLogDto?> Handle(GetAuditLogByIdQuery request, CancellationToken cancellationToken)
    {
        var log = await _repo.GetByIdAsync(request.Id, cancellationToken);

        if (log == null) return null;

        return new AuditLogDto
        {
            Id = log.Id,
            UserId = log.UserId,
            TableName = log.TableName,
            Action = log.Action,
            Timestamp = log.Timestamp,
            KeyValues = log.KeyValues,
            OldValues = log.OldValues,
            NewValues = log.NewValues
        };
    }
}
