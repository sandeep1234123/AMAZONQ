using AssetPulse.Application.Common.Interfaces;
using MediatR;

namespace AssetPulse.Application.Performance.Queries;

public record GetApiMetricsQuery(DateTime From, DateTime To) : IRequest<object>;
public record GetThroughputQuery(DateTime From, DateTime To) : IRequest<object>;

public class GetApiMetricsQueryHandler(IPerformanceRepository repo) : IRequestHandler<GetApiMetricsQuery, object>
{
    public async Task<object> Handle(GetApiMetricsQuery r, CancellationToken ct) =>
        await repo.GetApiMetricsAsync(r.From, r.To);
}

public class GetThroughputQueryHandler(IPerformanceRepository repo) : IRequestHandler<GetThroughputQuery, object>
{
    public async Task<object> Handle(GetThroughputQuery r, CancellationToken ct) =>
        await repo.GetThroughputAsync(r.From, r.To);
}
