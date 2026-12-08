using Application.Queries;
using Domain.Entities;
using Domain.Interfaces;
using MediatR;

namespace Application.Handlers;

public class GetAllInstallationsHandler : IRequestHandler<GetAllInstallationsQuery, List<MeterInstallation>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAllInstallationsHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<List<MeterInstallation>> Handle(GetAllInstallationsQuery request, CancellationToken cancellationToken)
    {
        var installations = await _unitOfWork.MeterInstallations.GetAllAsync();
        return installations.ToList();
    }
}