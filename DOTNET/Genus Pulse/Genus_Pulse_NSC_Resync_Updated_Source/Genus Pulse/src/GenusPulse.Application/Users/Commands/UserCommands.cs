using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Application.Auth;
using GenusPulse.Domain.Users;
using GenusPulse.SharedKernel.Exceptions;
using MediatR;

namespace GenusPulse.Application.Users.Commands;

public record CreateUserCommand(string Username, string Password, string FullName, string Email, string Mobile, long RoleId) : IRequest<long>;
public record UpdateUserCommand(long UserId, string FullName, string Email, string Mobile, bool IsActive, long RoleId) : IRequest<bool>;
public record DeactivateUserCommand(long UserId) : IRequest<bool>;

public class CreateUserCommandHandler(IUserRepository userRepo, IRoleRepository roleRepo)
    : IRequestHandler<CreateUserCommand, long>
{
    public async Task<long> Handle(CreateUserCommand request, CancellationToken ct)
    {
        if (await userRepo.ExistsAsync(request.Username))
            throw new ValidationException(["Username already exists."]);

        _ = await roleRepo.GetByIdAsync(request.RoleId)
            ?? throw new NotFoundException("Role", request.RoleId);

        var user = new User
        {
            Username           = request.Username,
            PasswordHash       = CredentialPasswordHasher.Hash(request.Password),
            FullName           = request.FullName,
            Email              = request.Email,
            Mobile             = request.Mobile,
            IsActive           = true,
            MustChangePassword = true,
            CreatedOn          = DateTime.UtcNow,
            UserRoles          = [new UserRole { RoleId = request.RoleId, AssignedOn = DateTime.UtcNow }]
        };
        var id = await userRepo.CreateAsync(user);
        await userRepo.AssignRoleAsync(id, request.RoleId);
        return id;
    }
}

public class UpdateUserCommandHandler(IUserRepository userRepo)
    : IRequestHandler<UpdateUserCommand, bool>
{
    public async Task<bool> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var user = await userRepo.GetByIdAsync(request.UserId)
            ?? throw new NotFoundException("User", request.UserId);

        user.FullName = request.FullName;
        user.Email    = request.Email;
        user.Mobile   = request.Mobile;
        user.IsActive = request.IsActive;
        await userRepo.UpdateAsync(user);
        await userRepo.AssignRoleAsync(request.UserId, request.RoleId);
        return true;
    }
}

public class DeactivateUserCommandHandler(IUserRepository userRepo)
    : IRequestHandler<DeactivateUserCommand, bool>
{
    public async Task<bool> Handle(DeactivateUserCommand request, CancellationToken ct)
    {
        _ = await userRepo.GetByIdAsync(request.UserId)
            ?? throw new NotFoundException("User", request.UserId);
        await userRepo.DeactivateAsync(request.UserId);
        return true;
    }
}
