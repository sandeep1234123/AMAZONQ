using Domain.Entities;
using MediatR;

namespace Application.Queries;

public class GetAllAuditLogsRawQuery : IRequest<List<AuditLog>>
{
}