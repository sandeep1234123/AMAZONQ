using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductApp.Application.DTOs;
using ProductApp.Application.Interfaces;

namespace ProductApp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _userService.GetAllAsync();
        return Ok(new { success = true, data = users });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _userService.GetByIdAsync(id);
        if (user == null)
            return NotFound(new { success = false, message = "User not found" });

        return Ok(new { success = true, data = user });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserDto createDto)
    {
        var user = await _userService.CreateAsync(createDto);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, 
            new { success = true, data = user });
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto updateDto)
    {
        var user = await _userService.UpdateAsync(id, updateDto);
        if (user == null)
            return NotFound(new { success = false, message = "User not found" });

        return Ok(new { success = true, data = user });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _userService.DeleteAsync(id);
        if (!result)
            return NotFound(new { success = false, message = "User not found" });

        return Ok(new { success = true, data = true });
    }

    [HttpPost("{id}/assign-role")]
    public async Task<IActionResult> AssignRole(int id, [FromBody] AssignRoleDto assignDto)
    {
        var result = await _userService.AssignRoleAsync(id, assignDto.RoleId);
        if (!result)
            return BadRequest(new { success = false, message = "Failed to assign role" });

        return Ok(new { success = true, data = true });
    }
}