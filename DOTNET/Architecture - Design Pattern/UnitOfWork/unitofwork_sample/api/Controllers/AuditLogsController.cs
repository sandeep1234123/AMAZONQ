using Domain.Entities;
using Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuditController : ControllerBase
{
    private readonly IUnitOfWork _uow;

    public AuditController(IUnitOfWork uow) => _uow = uow;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var logs = await _uow.AuditLogs.GetAllAsync();
        return Ok(logs);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AuditLog log)
    {
        await _uow.AuditLogs.AddAsync(log);
        await _uow.CompleteAsync();
        return CreatedAtAction(nameof(GetById), new { id = log.Id }, log);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var item = await _uow.AuditLogs.GetByIdAsync(id);
        if (item == null) return NotFound();
        return Ok(item);
    }
}
