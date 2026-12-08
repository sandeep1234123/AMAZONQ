using MediatR;
using Domain.Entities;

namespace Application.AuditLogs.Queries;

public record GetAllAuditLogsQuery() : IRequest<IEnumerable<AuditLog>>;
