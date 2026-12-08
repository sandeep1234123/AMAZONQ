using AssetPulse.Application.Common.Interfaces;
using AssetPulse.SharedKernel.Models;
using MediatR;

namespace AssetPulse.Application.Dashboard.Queries;

public record GetExecutiveSummaryQuery(DateTime Date) : IRequest<object>;
public record GetIntegrationSummaryQuery(DateTime From, DateTime To) : IRequest<object>;
public record GetDailyTrendQuery(DateTime From, DateTime To) : IRequest<object>;

public class GetExecutiveSummaryQueryHandler(IDashboardRepository repo) : IRequestHandler<GetExecutiveSummaryQuery, object>
{
    public async Task<object> Handle(GetExecutiveSummaryQuery request, CancellationToken ct) =>
        await repo.GetExecutiveSummaryAsync(request.Date);
}

public class GetIntegrationSummaryQueryHandler(IDashboardRepository repo) : IRequestHandler<GetIntegrationSummaryQuery, object>
{
    public async Task<object> Handle(GetIntegrationSummaryQuery request, CancellationToken ct) =>
        await repo.GetIntegrationSummaryAsync(request.From, request.To);
}

public class GetDailyTrendQueryHandler(IDashboardRepository repo) : IRequestHandler<GetDailyTrendQuery, object>
{
    public async Task<object> Handle(GetDailyTrendQuery request, CancellationToken ct) =>
        await repo.GetDailyTrendAsync(request.From, request.To);
}
