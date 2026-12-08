using Application.DTOs;
using Application.Queries;
using Domain.Interfaces;
using MediatR;

namespace Application.Handlers;

public class GetAllAuditLogsHandler : IRequestHandler<GetAllAuditLogsQuery, IEnumerable<AuditLogDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllAuditLogsHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<AuditLogDto>> Handle(GetAllAuditLogsQuery request, CancellationToken cancellationToken)
    {
        var auditLogs = await _unitOfWork.AuditLogs.GetAllAsync();
        
        return auditLogs.Select(a => new AuditLogDto
        {
            Id = a.Id,
            TableName = a.TableName,
            Action = a.Action,
            UserId = a.UserId,
            Timestamp = a.Timestamp,
            Details = a.Details
        }).OrderByDescending(a => a.Timestamp);
    }
}
