using AssetPulse.Application.Common.Interfaces;
using AssetPulse.SharedKernel.Models;
using MediatR;

namespace AssetPulse.Application.Reports.Queries;

public record GetMcoReportQuery(DateTime From, DateTime To, string? Status, int Page, int PageSize) : IRequest<PagedResponse<object>>;
public record GetNscReportQuery(DateTime From, DateTime To, string? Status, int Page, int PageSize) : IRequest<PagedResponse<object>>;
public record GetInitialMasterSyncReportQuery(DateTime From, DateTime To, string? Status, int Page, int PageSize) : IRequest<PagedResponse<object>>;
public record GetAttributeChangeReportQuery(DateTime From, DateTime To, string? Status, int Page, int PageSize) : IRequest<PagedResponse<object>>;

public class GetMcoReportQueryHandler(IReportRepository repo) : IRequestHandler<GetMcoReportQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetMcoReportQuery r, CancellationToken ct) =>
        await repo.GetMcoReportAsync(r.From, r.To, r.Status, r.Page, r.PageSize);
}

public class GetNscReportQueryHandler(IReportRepository repo) : IRequestHandler<GetNscReportQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetNscReportQuery r, CancellationToken ct) =>
        await repo.GetNscReportAsync(r.From, r.To, r.Status, r.Page, r.PageSize);
}

public class GetInitialMasterSyncReportQueryHandler(IReportRepository repo) : IRequestHandler<GetInitialMasterSyncReportQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetInitialMasterSyncReportQuery r, CancellationToken ct) =>
        await repo.GetInitialMasterSyncReportAsync(r.From, r.To, r.Status, r.Page, r.PageSize);
}

public class GetAttributeChangeReportQueryHandler(IReportRepository repo) : IRequestHandler<GetAttributeChangeReportQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetAttributeChangeReportQuery r, CancellationToken ct) =>
        await repo.GetAttributeChangeReportAsync(r.From, r.To, r.Status, r.Page, r.PageSize);
}
