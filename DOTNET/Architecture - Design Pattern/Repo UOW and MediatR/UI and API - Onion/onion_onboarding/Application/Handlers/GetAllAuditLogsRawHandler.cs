using Application.Queries;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;
using System.Linq;

namespace Application.Handlers;

public class GetAllAuditLogsRawHandler : IRequestHandler<GetAllAuditLogsRawQuery, List<AuditLog>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllAuditLogsRawHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<AuditLog>> Handle(GetAllAuditLogsRawQuery request, CancellationToken cancellationToken)
    {
        var auditLogs = await _unitOfWork.AuditLogs.GetAllAsync();
        return auditLogs.ToList();
    }
}