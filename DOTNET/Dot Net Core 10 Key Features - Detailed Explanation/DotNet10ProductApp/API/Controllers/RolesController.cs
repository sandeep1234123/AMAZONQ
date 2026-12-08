using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductApp.Application.DTOs;
using ProductApp.Application.Interfaces;

namespace ProductApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class RolesController : ControllerBase
{
    private readonly IRoleService _roleService;

    public RolesController(IRoleService roleService)
    {
        _roleService = roleService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var roles = await _roleService.GetAllAsync();
        return Ok(new { success = true, data = roles });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var role = await _roleService.GetByIdAsync(id);
        if (role == null)
            return NotFound(new { success = false, message = "Role not found" });

        return Ok(new { success = true, data = role });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRoleDto createDto)
    {
        var role = await _roleService.CreateAsync(createDto);
        return CreatedAtAction(nameof(GetById), new { id = role.Id }, 
            new { success = true, data = role });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] CreateRoleDto updateDto)
    {
        var role = await _roleService.UpdateAsync(id, updateDto);
        if (role == null)
            return NotFound(new { success = false, message = "Role not found" });

        return Ok(new { success = true, data = role });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _roleService.DeleteAsync(id);
        if (!result)
            return NotFound(new { success = false, message = "Role not found" });

        return Ok(new { success = true, data = true });
    }
}