using Microsoft.EntityFrameworkCore;
using ProductApp.Domain.Entities;
using ProductApp.Infrastructure.Persistence;

namespace ProductApp.Infrastructure.Repositories;

public class RoleRepository : IRoleRepository
{
    private readonly ProductAppDbContext _context;

    public RoleRepository(ProductAppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Role>> GetAllAsync()
    {
        return await _context.Roles.ToListAsync();
    }

    public async Task<Role?> GetByIdAsync(int id)
    {
        return await _context.Roles.FindAsync(id);
    }

    public async Task<Role> CreateAsync(Role role)
    {
        role.CreatedAt = DateTime.UtcNow;
        _context.Roles.Add(role);
        await _context.SaveChangesAsync();
        return role;
    }

    public async Task<Role?> UpdateAsync(Role role)
    {
        var existing = await _context.Roles.FindAsync(role.Id);
        if (existing == null) return null;

        existing.Name = role.Name;
        existing.Description = role.Description;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var role = await _context.Roles.FindAsync(id);
        if (role == null) return false;

        _context.Roles.Remove(role);
        await _context.SaveChangesAsync();
        return true;
    }
}