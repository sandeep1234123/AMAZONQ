using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Models;
using MediatR;

namespace GenusPulse.Application.Audit.Queries;

public record GetAuditLogsQuery(string? Module, string? Action, DateTime? From, DateTime? To, int Page, int PageSize) : IRequest<PagedResponse<object>>;
public record GetErrorLogsQuery(string? Module, string? Severity, DateTime? From, DateTime? To, int Page, int PageSize) : IRequest<PagedResponse<object>>;

public class GetAuditLogsQueryHandler(IAuditRepository repo) : IRequestHandler<GetAuditLogsQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetAuditLogsQuery r, CancellationToken ct) =>
        await repo.GetAuditLogsAsync(r.Module, r.Action, r.From, r.To, r.Page, r.PageSize);
}

public class GetErrorLogsQueryHandler(IAuditRepository repo) : IRequestHandler<GetErrorLogsQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetErrorLogsQuery r, CancellationToken ct) =>
        await repo.GetErrorLogsAsync(r.Module, r.Severity, r.From, r.To, r.Page, r.PageSize);
}
