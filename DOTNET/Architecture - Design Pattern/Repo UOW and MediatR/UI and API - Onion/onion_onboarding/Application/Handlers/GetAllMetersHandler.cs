using Application.Queries;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;

namespace Application.Handlers;

public class GetAllMetersHandler : IRequestHandler<GetAllMetersQuery, List<Meter>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllMetersHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<Meter>> Handle(GetAllMetersQuery request, CancellationToken cancellationToken)
    {
        var meters = await _unitOfWork.Meters.GetAllAsync();
        return meters.ToList();
    }
}