using ProductApp.Application.DTOs;

namespace ProductApp.Application.Interfaces;

public interface IRoleService
{
    Task<IEnumerable<RoleDto>> GetAllAsync();
    Task<RoleDto?> GetByIdAsync(int id);
    Task<RoleDto> CreateAsync(CreateRoleDto createDto);
    Task<RoleDto?> UpdateAsync(int id, CreateRoleDto updateDto);
    Task<bool> DeleteAsync(int id);
}