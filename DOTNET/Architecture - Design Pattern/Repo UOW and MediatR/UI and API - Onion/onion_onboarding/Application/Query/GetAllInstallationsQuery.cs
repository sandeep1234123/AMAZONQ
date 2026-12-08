using Domain.Entities;
using MediatR;

namespace Application.Queries;

public class GetAllInstallationsQuery : IRequest<List<MeterInstallation>>
{
}