using MediatR;

namespace Application.Commands;

public class CreateConsumerCommand : IRequest<Guid>
{
    public string Name { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string Mobile { get; set; } = null!;
    public string UserId { get; set; } = null!;
}
