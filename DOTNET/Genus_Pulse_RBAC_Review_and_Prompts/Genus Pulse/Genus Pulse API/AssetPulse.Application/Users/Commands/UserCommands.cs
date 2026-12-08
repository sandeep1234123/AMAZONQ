using GenusPulse.Application.Common.Interfaces;
using GenusPulse.Domain.Users;
using GenusPulse.SharedKernel.Exceptions;
using MediatR;

namespace GenusPulse.Application.Users.Commands;

public record CreateUserCommand(string Username, string Password, string FullName, string Email, string Mobile, long RoleId) : IRequest<long>;
public record UpdateUserCommand(long UserId, string FullName, string Email, string Mobile, bool IsActive, long RoleId) : IRequest<bool>;
public record DeleteUserCommand(long UserId) : IRequest<bool>;

public class CreateUserCommandHandler(IUserRepository userRepo, IRoleRepository roleRepo)
    : IRequestHandler<CreateUserCommand, long>
{
    public async Task<long> Handle(CreateUserCommand request, CancellationToken ct)
    {
        var existing = await userRepo.GetByUsernameAsync(request.Username);
        if (existing is not null)
            throw new ValidationException(["Username already exists."]);

        _ = await roleRepo.GetByIdAsync(request.RoleId)
            ?? throw new NotFoundException("Role", request.RoleId);

        var user = new User
        {
            Username           = request.Username,
            PasswordHash       = request.Password,   // stored as plain text — matches real DB
            FullName           = request.FullName,
            Email              = request.Email,
            Mobile             = request.Mobile,
            IsActive           = true,
            MustChangePassword = false,
            CreatedOn          = DateTime.UtcNow,
            UserRoles          = [new UserRole { RoleId = request.RoleId, AssignedOn = DateTime.UtcNow }]
        };
        return await userRepo.CreateAsync(user);
    }
}

public class UpdateUserCommandHandler(IUserRepository userRepo)
    : IRequestHandler<UpdateUserCommand, bool>
{
    public async Task<bool> Handle(UpdateUserCommand request, CancellationToken ct)
    {
        var user = await userRepo.GetByIdAsync(request.UserId)
            ?? throw new NotFoundException("User", request.UserId);

        user.FullName  = request.FullName;
        user.Email     = request.Email;
        user.Mobile    = request.Mobile;
        user.IsActive  = request.IsActive;
        user.UserRoles = [new UserRole { UserId = request.UserId, RoleId = request.RoleId, AssignedOn = DateTime.UtcNow }];
        await userRepo.UpdateAsync(user);
        return true;
    }
}

public class DeleteUserCommandHandler(IUserRepository userRepo)
    : IRequestHandler<DeleteUserCommand, bool>
{
    public async Task<bool> Handle(DeleteUserCommand request, CancellationToken ct)
    {
        await userRepo.DeleteAsync(request.UserId);
        return true;
    }
}
