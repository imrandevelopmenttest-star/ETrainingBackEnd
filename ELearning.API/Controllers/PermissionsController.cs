using ELearning.API.Authorization;
using ELearning.Application.DTOs.Permission;
using ELearning.Core.Entities;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PermissionsController : ControllerBase
{
    private readonly AppDbContext _context;

    public PermissionsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [HasPermission("permissions.view")]
    public async Task<IActionResult> GetAll()
    {
        var permissions = await _context.Permissions
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Name)
            .ToListAsync();

        var result = permissions.Select(p => new PermissionResponseDto
        {
            Id = p.Id,
            Name = p.Name,
            DisplayName = p.DisplayName,
            Module = p.Module,
            CreatedAt = p.CreatedAt
        });

        return Ok(result);
    }

    [HttpGet("grouped")]
    [HasPermission("permissions.view")]
    public async Task<IActionResult> GetGroupedByModule()
    {
        var permissions = await _context.Permissions
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Name)
            .ToListAsync();

        var grouped = permissions
            .GroupBy(p => p.Module)
            .Select(g => new
            {
                Module = g.Key,
                Permissions = g.Select(p => new PermissionResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    DisplayName = p.DisplayName,
                    Module = p.Module,
                    CreatedAt = p.CreatedAt
                }).ToList()
            });

        return Ok(grouped);
    }

    [HttpGet("{id}")]
    [HasPermission("permissions.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var permission = await _context.Permissions.FindAsync(id);

        if (permission == null)
            return NotFound();

        return Ok(new PermissionResponseDto
        {
            Id = permission.Id,
            Name = permission.Name,
            DisplayName = permission.DisplayName,
            Module = permission.Module,
            CreatedAt = permission.CreatedAt
        });
    }

    [HttpPost]
    [HasPermission("permissions.create")]
    public async Task<IActionResult> Create([FromBody] CreatePermissionDto dto)
    {
        // Check if permission name already exists
        var existingPermission = await _context.Permissions
            .FirstOrDefaultAsync(p => p.Name == dto.Name);
        if (existingPermission != null)
            return BadRequest(new { message = "Permission name already exists" });

        var permission = new Permission
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            DisplayName = dto.DisplayName,
            Module = dto.Module
        };

        await _context.Permissions.AddAsync(permission);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = permission.Id }, new PermissionResponseDto
        {
            Id = permission.Id,
            Name = permission.Name,
            DisplayName = permission.DisplayName,
            Module = permission.Module,
            CreatedAt = permission.CreatedAt
        });
    }

    [HttpPut("{id}")]
    [HasPermission("permissions.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdatePermissionDto dto)
    {
        var permission = await _context.Permissions.FindAsync(id);

        if (permission == null)
            return NotFound();

        if (dto.Name != null) permission.Name = dto.Name;
        if (dto.DisplayName != null) permission.DisplayName = dto.DisplayName;
        if (dto.Module != null) permission.Module = dto.Module;

        _context.Permissions.Update(permission);
        await _context.SaveChangesAsync();

        return Ok(new PermissionResponseDto
        {
            Id = permission.Id,
            Name = permission.Name,
            DisplayName = permission.DisplayName,
            Module = permission.Module,
            CreatedAt = permission.CreatedAt
        });
    }

    [HttpDelete("{id}")]
    [HasPermission("permissions.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var permission = await _context.Permissions
            .Include(p => p.RolePermissions)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (permission == null)
            return NotFound();

        // Check if permission is in use
        if (permission.RolePermissions.Any())
            return BadRequest(new { message = "Cannot delete permission that is assigned to roles. Remove it from roles first." });

        _context.Permissions.Remove(permission);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
