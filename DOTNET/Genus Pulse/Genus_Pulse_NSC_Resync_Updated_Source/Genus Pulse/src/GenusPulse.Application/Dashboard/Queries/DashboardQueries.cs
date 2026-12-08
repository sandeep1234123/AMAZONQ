using GenusPulse.Application.Common.Interfaces;
using MediatR;

namespace GenusPulse.Application.Dashboard.Queries;

public record GetDashboardSummaryQuery : IRequest<object>;

public class GetDashboardSummaryQueryHandler(IDashboardRepository repo)
    : IRequestHandler<GetDashboardSummaryQuery, object>
{
    public async Task<object> Handle(GetDashboardSummaryQuery request, CancellationToken ct) =>
        await repo.GetMiSummaryAsync();
}
