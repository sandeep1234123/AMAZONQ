using GenusPulse.Application.Common.Interfaces;
using GenusPulse.SharedKernel.Models;
using MediatR;

namespace GenusPulse.Application.Scheduler.Queries;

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
