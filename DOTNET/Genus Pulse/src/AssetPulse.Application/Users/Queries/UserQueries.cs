using AssetPulse.Application.Common.Interfaces;
using AssetPulse.SharedKernel.Exceptions;
using AssetPulse.SharedKernel.Models;
using MediatR;

namespace AssetPulse.Application.Users.Queries;

public record GetUsersQuery(int Page, int PageSize, string? Search) : IRequest<PagedResponse<UserDto>>;
public record GetUserByIdQuery(long UserId) : IRequest<UserDto>;

public class GetUsersQueryHandler(IUserRepository repo) : IRequestHandler<GetUsersQuery, PagedResponse<UserDto>>
{
    public async Task<PagedResponse<UserDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        var result = await repo.GetAllAsync(request.Page, request.PageSize, request.Search);
        return new PagedResponse<UserDto>
        {
            Items      = result.Items.Select(u => new UserDto(u.UserId, u.Username, u.FullName, u.Email,
                             u.IsActive, u.MustChangePassword, u.LastLogin, u.CreatedOn,
                             u.UserRoles.Select(r => new RoleSummary(r.RoleId, r.Role?.RoleName ?? "")).ToList())),
            TotalCount = result.TotalCount,
            Page       = result.Page,
            PageSize   = result.PageSize
        };
    }
}

public class GetUserByIdQueryHandler(IUserRepository repo) : IRequestHandler<GetUserByIdQuery, UserDto>
{
    public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        var u = await repo.GetByIdAsync(request.UserId)
            ?? throw new NotFoundException("User", request.UserId);
        return new UserDto(u.UserId, u.Username, u.FullName, u.Email,
            u.IsActive, u.MustChangePassword, u.LastLogin, u.CreatedOn,
            u.UserRoles.Select(r => new RoleSummary(r.RoleId, r.Role?.RoleName ?? "")).ToList());
    }
}

public record RoleSummary(long RoleId, string RoleName);
public record UserDto(long UserId, string Username, string FullName, string Email,
    bool IsActive, bool MustChangePassword, DateTime? LastLogin, DateTime CreatedOn,
    List<RoleSummary> Roles);
