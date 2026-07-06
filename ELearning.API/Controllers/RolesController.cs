using ELearning.API.Authorization;
using ELearning.Application.DTOs.Role;
using ELearning.Core.Entities;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly AppDbContext _context;

    public RolesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [HasPermission("roles.view")]
    public async Task<IActionResult> GetAll()
    {
        var roles = await _context.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Name)
            .ToListAsync();

        var result = roles.Select(r => new RoleDto
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            IsActive = r.IsActive,
            CreatedAt = r.CreatedAt,
            Permissions = r.RolePermissions.Select(rp => new PermissionDto
            {
                Id = rp.Permission.Id,
                Name = rp.Permission.Name,
                DisplayName = rp.Permission.DisplayName,
                Module = rp.Permission.Module
            }).ToList()
        });

        return Ok(result);
    }

    /// <summary>
    /// Get roles for dropdown (simplified, for user management)
    /// Requires users.view permission instead of roles.view
    /// </summary>
    [HttpGet("dropdown")]
    [HasPermission("users.view")]
    public async Task<IActionResult> GetForDropdown()
    {
        var roles = await _context.Roles
            .Where(r => r.IsActive)
            .OrderBy(r => r.Name)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync();

        return Ok(roles);
    }

    [HttpGet("{id}")]
    [HasPermission("roles.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var role = await _context.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (role == null)
            return NotFound();

        return Ok(new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            IsActive = role.IsActive,
            CreatedAt = role.CreatedAt,
            Permissions = role.RolePermissions.Select(rp => new PermissionDto
            {
                Id = rp.Permission.Id,
                Name = rp.Permission.Name,
                DisplayName = rp.Permission.DisplayName,
                Module = rp.Permission.Module
            }).ToList()
        });
    }

    [HttpPost]
    [HasPermission("roles.create")]
    public async Task<IActionResult> Create([FromBody] CreateRoleDto dto)
    {
        // Check if role name already exists
        var existingRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == dto.Name);
        if (existingRole != null)
            return BadRequest(new { message = "Role name already exists" });

        var role = new Role
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Description = dto.Description,
            IsActive = true
        };

        await _context.Roles.AddAsync(role);
        await _context.SaveChangesAsync();

        // Add permissions if provided
        if (dto.PermissionIds?.Any() == true)
        {
            foreach (var permissionId in dto.PermissionIds)
            {
                var rolePermission = new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permissionId
                };
                await _context.RolePermissions.AddAsync(rolePermission);
            }
            await _context.SaveChangesAsync();
        }

        // Reload with permissions
        var createdRole = await _context.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == role.Id);

        return CreatedAtAction(nameof(GetById), new { id = role.Id }, new RoleDto
        {
            Id = createdRole!.Id,
            Name = createdRole.Name,
            Description = createdRole.Description,
            IsActive = createdRole.IsActive,
            CreatedAt = createdRole.CreatedAt,
            Permissions = createdRole.RolePermissions.Select(rp => new PermissionDto
            {
                Id = rp.Permission.Id,
                Name = rp.Permission.Name,
                DisplayName = rp.Permission.DisplayName,
                Module = rp.Permission.Module
            }).ToList()
        });
    }

    [HttpPut("{id}")]
    [HasPermission("roles.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRoleDto dto)
    {
        var role = await _context.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (role == null)
            return NotFound();

        // Prevent modification of system roles
        if (role.Name is "SuperAdmin" or "Admin" or "Trainee" && dto.Name != null && dto.Name != role.Name)
            return BadRequest(new { message = "Cannot rename system roles" });

        if (dto.Name != null) role.Name = dto.Name;
        if (dto.Description != null) role.Description = dto.Description;
        if (dto.IsActive.HasValue) role.IsActive = dto.IsActive.Value;

        _context.Roles.Update(role);
        await _context.SaveChangesAsync();

        return Ok(new RoleDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            IsActive = role.IsActive,
            CreatedAt = role.CreatedAt,
            Permissions = role.RolePermissions.Select(rp => new PermissionDto
            {
                Id = rp.Permission.Id,
                Name = rp.Permission.Name,
                DisplayName = rp.Permission.DisplayName,
                Module = rp.Permission.Module
            }).ToList()
        });
    }

    [HttpDelete("{id}")]
    [HasPermission("roles.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var role = await _context.Roles
            .Include(r => r.Users)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (role == null)
            return NotFound();

        // Prevent deletion of system roles
        if (role.Name is "SuperAdmin" or "Admin" or "Trainee")
            return BadRequest(new { message = "Cannot delete system roles" });

        // Check if role is in use
        if (role.Users.Any())
            return BadRequest(new { message = "Cannot delete role that is assigned to users" });

        // Remove role permissions first
        var rolePermissions = await _context.RolePermissions
            .Where(rp => rp.RoleId == id)
            .ToListAsync();
        _context.RolePermissions.RemoveRange(rolePermissions);

        _context.Roles.Remove(role);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPut("{id}/permissions")]
    [HasPermission("roles.edit")]
    public async Task<IActionResult> AssignPermissions(Guid id, [FromBody] AssignPermissionsDto dto)
    {
        var role = await _context.Roles
            .Include(r => r.RolePermissions)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (role == null)
            return NotFound();

        // Remove existing permissions
        _context.RolePermissions.RemoveRange(role.RolePermissions);

        // Add new permissions
        foreach (var permissionId in dto.PermissionIds)
        {
            var permission = await _context.Permissions.FindAsync(permissionId);
            if (permission != null)
            {
                var rolePermission = new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = permissionId
                };
                await _context.RolePermissions.AddAsync(rolePermission);
            }
        }

        await _context.SaveChangesAsync();

        // Reload with new permissions
        var updatedRole = await _context.Roles
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .FirstOrDefaultAsync(r => r.Id == id);

        return Ok(new RoleDto
        {
            Id = updatedRole!.Id,
            Name = updatedRole.Name,
            Description = updatedRole.Description,
            IsActive = updatedRole.IsActive,
            CreatedAt = updatedRole.CreatedAt,
            Permissions = updatedRole.RolePermissions.Select(rp => new PermissionDto
            {
                Id = rp.Permission.Id,
                Name = rp.Permission.Name,
                DisplayName = rp.Permission.DisplayName,
                Module = rp.Permission.Module
            }).ToList()
        });
    }
}
