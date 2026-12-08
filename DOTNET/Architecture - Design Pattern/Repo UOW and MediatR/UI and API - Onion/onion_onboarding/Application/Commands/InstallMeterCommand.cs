using MediatR;

namespace Application.Commands;

public class InstallMeterCommand : IRequest<Guid>
{
    public Guid MeterId { get; set; }
    public Guid ConsumerId { get; set; }
    public DateTime InstalledOn { get; set; }
    public string UserId { get; set; } = null!;
}
