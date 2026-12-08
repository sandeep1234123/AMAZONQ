using Application.DTOs;
using MediatR;
using System.Collections.Generic;

public record GetAllAuditLogsQuery() : IRequest<List<AuditLogDto>>;
