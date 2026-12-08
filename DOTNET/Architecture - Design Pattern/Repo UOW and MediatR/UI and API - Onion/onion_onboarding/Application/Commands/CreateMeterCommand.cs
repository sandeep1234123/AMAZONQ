using MediatR;

namespace Application.Commands;

public class CreateMeterCommand : IRequest<Guid>
{
    public string SerialNumber { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string UserId { get; set; } = null!;
}
