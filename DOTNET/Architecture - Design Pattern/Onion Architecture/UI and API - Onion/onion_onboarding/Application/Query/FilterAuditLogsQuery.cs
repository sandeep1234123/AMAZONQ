using Application.DTOs;
using MediatR;
using System;
using System.Collections.Generic;

public record FilterAuditLogsQuery(
    string? TableName,
    string? Action,
    string? UserId,
    DateTime? FromDate,
    DateTime? ToDate
) : IRequest<List<AuditLogDto>>;
