using Microsoft.AspNetCore.Identity;
using ProductApp.Application.DTOs;
using ProductApp.Application.Interfaces;
using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Repositories;

namespace ProductApp.Application.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly PasswordHasher<User> _passwordHasher;

    public UserService(IUserRepository userRepository)
    {
        _userRepository = userRepository;
        _passwordHasher = new PasswordHasher<User>();
    }

    public async Task<IEnumerable<UserDto>> GetAllAsync()
    {
        var users = await _userRepository.GetAllAsync();
        return users.Select(u => new UserDto
        {
            Id = u.Id,
            Username = u.Username,
            Email = u.Email,
            IsActive = u.IsActive,
            CreatedAt = u.CreatedAt,
            Roles = u.UserRoles.Select(ur => ur.Role.Name).ToList()
        });
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var user = await _userRepository.GetByIdAsync(id);
        return user == null ? null : new UserDto
        {
            Id = user.Id,
            Username = user.Username,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            Roles = user.UserRoles.Select(ur => ur.Role.Name).ToList()
        };
    }

    public async Task<UserDto> CreateAsync(CreateUserDto createDto)
    {
        var user = new User
        {
            Username = createDto.Username,
            Email = createDto.Email,
            IsActive = true
        };

        user.PasswordHash = _passwordHasher.HashPassword(user, createDto.Password);
        
        var created = await _userRepository.CreateAsync(user);
        return new UserDto
        {
            Id = created.Id,
            Username = created.Username,
            Email = created.Email,
            IsActive = created.IsActive,
            CreatedAt = created.CreatedAt,
            Roles = new List<string>()
        };
    }

    public async Task<UserDto?> UpdateAsync(int id, UpdateUserDto updateDto)
    {
        var existing = await _userRepository.GetByIdAsync(id);
        if (existing == null) return null;

        if (!string.IsNullOrEmpty(updateDto.Username))
            existing.Username = updateDto.Username;
        if (!string.IsNullOrEmpty(updateDto.Email))
            existing.Email = updateDto.Email;
        if (updateDto.IsActive.HasValue)
            existing.IsActive = updateDto.IsActive.Value;

        var updated = await _userRepository.UpdateAsync(existing);
        return updated == null ? null : new UserDto
        {
            Id = updated.Id,
            Username = updated.Username,
            Email = updated.Email,
            IsActive = updated.IsActive,
            CreatedAt = updated.CreatedAt,
            Roles = updated.UserRoles.Select(ur => ur.Role.Name).ToList()
        };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        return await _userRepository.DeleteAsync(id);
    }

    public async Task<bool> AssignRoleAsync(int userId, int roleId)
    {
        return await _userRepository.AssignRoleAsync(userId, roleId);
    }
}