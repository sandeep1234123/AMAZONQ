using MediatR;

namespace Application.Commands;

public class UpdateMeterCommand : IRequest<bool>
{
    public Guid Id { get; set; }
    public string SerialNumber { get; set; } = null!;
    public string Model { get; set; } = null!;
    public string UserId { get; set; } = null!;
}