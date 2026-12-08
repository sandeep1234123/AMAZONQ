using ProductApp.Application.DTOs;
using ProductApp.Application.Interfaces;
using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Repositories;

namespace ProductApp.Application.Services;

public class RoleService : IRoleService
{
    private readonly IRoleRepository _roleRepository;

    public RoleService(IRoleRepository roleRepository)
    {
        _roleRepository = roleRepository;
    }

    public async Task<IEnumerable<RoleDto>> GetAllAsync()
    {
        var roles = await _roleRepository.GetAllAsync();
        return roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description
        });
    }

    public async Task<RoleDto?> GetByIdAsync(int id)
    {
        var role = await _roleRepository.GetByIdAsync(id);
        return role == null ? null : new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description
        };
    }

    public async Task<RoleDto> CreateAsync(CreateRoleDto createDto)
    {
        var role = new Role
        {
            Name = createDto.Name,
            Description = createDto.Description
        };

        var created = await _roleRepository.CreateAsync(role);
        return new RoleDto
        {
            Id = created.Id,
            Name = created.Name,
            Description = created.Description
        };
    }

    public async Task<RoleDto?> UpdateAsync(int id, CreateRoleDto updateDto)
    {
        var existing = await _roleRepository.GetByIdAsync(id);
        if (existing == null) return null;

        existing.Name = updateDto.Name;
        existing.Description = updateDto.Description;

        var updated = await _roleRepository.UpdateAsync(existing);
        return updated == null ? null : new RoleDto
        {
            Id = updated.Id,
            Name = updated.Name,
            Description = updated.Description
        };
    }

    public async Task<bool> DeleteAsync(int id)
    {
        return await _roleRepository.DeleteAsync(id);
    }
}