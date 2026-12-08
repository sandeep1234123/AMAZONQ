using Application.DTOs;
using Domain.Interfaces;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Handlers;

public class GetAllAuditLogsQueryHandler : IRequestHandler<GetAllAuditLogsQuery, List<AuditLogDto>>
{
    private readonly IAuditLogRepository _repo;

    public GetAllAuditLogsQueryHandler(IAuditLogRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<AuditLogDto>> Handle(GetAllAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var data = await _repo.GetAllAsync(cancellationToken);

        return data.Select(x => new AuditLogDto
        {
            Id = x.Id,
            UserId = x.UserId,
            TableName = x.TableName,
            Action = x.Action,
            Timestamp = x.Timestamp,
            KeyValues = x.KeyValues,
            OldValues = x.OldValues,
            NewValues = x.NewValues
        }).ToList();
    }
}
