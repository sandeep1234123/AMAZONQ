using Domain.Entities;
using MediatR;

namespace Application.Queries;

public class GetAllConsumersQuery : IRequest<IEnumerable<Consumer>>
{
}