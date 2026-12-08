using Application.Queries;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;

namespace Application.Handlers;

public class GetAllConsumersHandler : IRequestHandler<GetAllConsumersQuery, IEnumerable<Consumer>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllConsumersHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<Consumer>> Handle(GetAllConsumersQuery request, CancellationToken cancellationToken)
    {
        var consumers = await _unitOfWork.Consumers.GetAllAsync();
        return consumers.ToList();
    }
}