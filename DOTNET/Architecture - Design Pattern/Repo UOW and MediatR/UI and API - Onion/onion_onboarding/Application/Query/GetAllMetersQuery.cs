using Domain.Entities;
using MediatR;

namespace Application.Queries;

public class GetAllMetersQuery : IRequest<List<Meter>>
{
}