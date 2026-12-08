using MediatR;

namespace Application.Commands;

public class DeleteInstallationCommand : IRequest<bool>
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
}