using GenusPulse.Application.Common.Interfaces;
using MediatR;

namespace GenusPulse.Application.Health.Queries;

public record GetApiHealthQuery : IRequest<object>;
public record GetUtilityStatusQuery : IRequest<object>;
public record GetInfrastructureHealthQuery : IRequest<object>;

public class GetApiHealthQueryHandler(IHealthRepository repo) : IRequestHandler<GetApiHealthQuery, object>
{
    public async Task<object> Handle(GetApiHealthQuery r, CancellationToken ct) =>
        await repo.GetApiHealthStatusAsync();
}

public class GetUtilityStatusQueryHandler(IHealthRepository repo) : IRequestHandler<GetUtilityStatusQuery, object>
{
    public async Task<object> Handle(GetUtilityStatusQuery r, CancellationToken ct) =>
        await repo.GetUtilityStatusAsync();
}

public class GetInfrastructureHealthQueryHandler(IHealthRepository repo) : IRequestHandler<GetInfrastructureHealthQuery, object>
{
    public async Task<object> Handle(GetInfrastructureHealthQuery r, CancellationToken ct) =>
        await repo.GetInfrastructureHealthAsync();
}
