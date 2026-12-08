using MediatR;
using Domain.Entities;

namespace Application.AuditLogs.Commands;

public record CreateAuditLogCommand(string TableName, string Action, string UserId, string? Details) : IRequest<AuditLog>;
