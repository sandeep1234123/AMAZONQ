using Application.DTOs;
using MediatR;

namespace Application.Queries;

public class GetAllAuditLogsQuery : IRequest<IEnumerable<AuditLogDto>>
{
}
