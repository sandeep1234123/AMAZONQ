using AssetPulse.Application.Common.Interfaces;
using AssetPulse.SharedKernel.Models;
using MediatR;

namespace AssetPulse.Application.Scheduler.Queries;

public record GetSchedulerStatusQuery : IRequest<object>;
public record GetSchedulerHistoryQuery(string? SchedulerName, DateTime? From, DateTime? To, int Page, int PageSize) : IRequest<PagedResponse<object>>;

public class GetSchedulerStatusQueryHandler(ISchedulerRepository repo) : IRequestHandler<GetSchedulerStatusQuery, object>
{
    public async Task<object> Handle(GetSchedulerStatusQuery r, CancellationToken ct) =>
        await repo.GetSchedulerStatusAsync();
}

public class GetSchedulerHistoryQueryHandler(ISchedulerRepository repo) : IRequestHandler<GetSchedulerHistoryQuery, PagedResponse<object>>
{
    public async Task<PagedResponse<object>> Handle(GetSchedulerHistoryQuery r, CancellationToken ct) =>
        await repo.GetSchedulerHistoryAsync(r.SchedulerName, r.From, r.To, r.Page, r.PageSize);
}
