using MediatR;

namespace Application.Commands;

public class DeleteMeterCommand : IRequest<bool>
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
}