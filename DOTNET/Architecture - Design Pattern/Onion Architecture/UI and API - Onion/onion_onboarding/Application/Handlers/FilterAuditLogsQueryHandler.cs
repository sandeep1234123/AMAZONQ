

using Application.DTOs;
using Domain.Interfaces;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Handlers;

public class FilterAuditLogsQueryHandler : IRequestHandler<FilterAuditLogsQuery, List<AuditLogDto>>
{
    private readonly IAuditLogRepository _repo;

    public FilterAuditLogsQueryHandler(IAuditLogRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<AuditLogDto>> Handle(FilterAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var logs = await _repo.FilterAsync(
            request.TableName,
            request.Action,
            request.UserId,
            request.FromDate,
            request.ToDate,
            cancellationToken
        );

        return logs.Select(x => new AuditLogDto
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
