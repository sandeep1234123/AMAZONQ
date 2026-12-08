using MediatR;

namespace Application.Commands;

public class UpdateConsumerCommand : IRequest<bool>
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Address { get; set; } = null!;
    public string Mobile { get; set; } = null!;
    public string UserId { get; set; } = null!;
}