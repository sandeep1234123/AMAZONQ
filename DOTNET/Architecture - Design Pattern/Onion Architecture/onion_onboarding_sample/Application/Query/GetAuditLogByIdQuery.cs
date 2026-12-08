using Application.DTOs;
using MediatR;
using System;

public record GetAuditLogByIdQuery(Guid Id) : IRequest<AuditLogDto?>;
