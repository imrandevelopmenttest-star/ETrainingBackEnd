using ELearning.Application.DTOs.EmailTemplate;
using ELearning.Core.Entities;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class EmailTemplateService : IEmailTemplateService
{
    private readonly AppDbContext _context;

    public EmailTemplateService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<EmailTemplateDto>> GetAllAsync(Guid? organizationId = null)
    {
        var query = _context.EmailTemplates
            .Include(e => e.Organization)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            // Only show organization-specific templates (each org has its own cloned copies)
            query = query.Where(e => e.OrganizationId == organizationId.Value);
        }

        var templates = await query.OrderBy(e => e.Type).ThenBy(e => e.Name).ToListAsync();
        return templates.Select(MapToDto);
    }

    public async Task<IEnumerable<EmailTemplateDto>> GetByTypeAsync(string type, Guid? organizationId = null)
    {
        var query = _context.EmailTemplates
            .Include(e => e.Organization)
            .Where(e => e.Type == type);

        if (organizationId.HasValue)
        {
            // Only show organization-specific templates
            query = query.Where(e => e.OrganizationId == organizationId.Value);
        }

        var templates = await query.OrderBy(e => e.Name).ToListAsync();
        return templates.Select(MapToDto);
    }

    public async Task<EmailTemplateDto?> GetByIdAsync(Guid id)
    {
        var template = await _context.EmailTemplates
            .Include(e => e.Organization)
            .FirstOrDefaultAsync(e => e.Id == id);

        return template != null ? MapToDto(template) : null;
    }

    public async Task<EmailTemplateDto?> GetByNameAsync(string name, Guid? organizationId = null)
    {
        var query = _context.EmailTemplates
            .Include(e => e.Organization)
            .Where(e => e.Name == name);

        if (organizationId.HasValue)
        {
            query = query.Where(e => e.OrganizationId == organizationId.Value);
        }
        else
        {
            query = query.Where(e => e.OrganizationId == null);
        }

        var template = await query.FirstOrDefaultAsync();
        return template != null ? MapToDto(template) : null;
    }

    public async Task<EmailTemplateDto?> GetEffectiveTemplateAsync(string name, Guid? organizationId)
    {
        // First try to find organization-specific template
        if (organizationId.HasValue)
        {
            var orgTemplate = await _context.EmailTemplates
                .Include(e => e.Organization)
                .Where(e => e.Name == name && e.OrganizationId == organizationId.Value && e.IsActive)
                .FirstOrDefaultAsync();

            if (orgTemplate != null)
                return MapToDto(orgTemplate);
        }

        // Fall back to system default template
        var defaultTemplate = await _context.EmailTemplates
            .Include(e => e.Organization)
            .Where(e => e.Name == name && e.OrganizationId == null && e.IsActive)
            .FirstOrDefaultAsync();

        return defaultTemplate != null ? MapToDto(defaultTemplate) : null;
    }

    public async Task<EmailTemplateDto> CreateAsync(CreateEmailTemplateDto dto)
    {
        // Check for duplicate name within the same organization
        var existingTemplate = await _context.EmailTemplates
            .AnyAsync(e => e.Name == dto.Name && e.OrganizationId == dto.OrganizationId);

        if (existingTemplate)
            throw new InvalidOperationException($"A template with name '{dto.Name}' already exists for this organization.");

        var template = new EmailTemplate
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Subject = dto.Subject,
            Body = dto.Body,
            Type = dto.Type,
            Description = dto.Description,
            IsActive = dto.IsActive,
            IsDefault = dto.OrganizationId == null, // System templates are defaults
            OrganizationId = dto.OrganizationId
        };

        await _context.EmailTemplates.AddAsync(template);
        await _context.SaveChangesAsync();

        // Reload with organization
        var created = await _context.EmailTemplates
            .Include(e => e.Organization)
            .FirstOrDefaultAsync(e => e.Id == template.Id);

        return MapToDto(created!);
    }

    public async Task<EmailTemplateDto?> UpdateAsync(Guid id, UpdateEmailTemplateDto dto)
    {
        var template = await _context.EmailTemplates
            .Include(e => e.Organization)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (template == null)
            return null;

        if (dto.Name != null) template.Name = dto.Name;
        if (dto.Subject != null) template.Subject = dto.Subject;
        if (dto.Body != null) template.Body = dto.Body;
        if (dto.Type != null) template.Type = dto.Type;
        if (dto.Description != null) template.Description = dto.Description;
        if (dto.IsActive.HasValue) template.IsActive = dto.IsActive.Value;

        template.UpdatedAt = DateTime.UtcNow;

        _context.EmailTemplates.Update(template);
        await _context.SaveChangesAsync();

        return MapToDto(template);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var template = await _context.EmailTemplates.FindAsync(id);
        if (template == null)
            return false;

        // Prevent deletion of system default templates
        if (template.IsDefault && template.OrganizationId == null)
            throw new InvalidOperationException("Cannot delete system default templates.");

        _context.EmailTemplates.Remove(template);
        await _context.SaveChangesAsync();
        return true;
    }

    private static EmailTemplateDto MapToDto(EmailTemplate template)
    {
        return new EmailTemplateDto
        {
            Id = template.Id,
            Name = template.Name,
            Subject = template.Subject,
            Body = template.Body,
            Type = template.Type,
            Description = template.Description,
            IsActive = template.IsActive,
            IsDefault = template.IsDefault,
            OrganizationId = template.OrganizationId,
            OrganizationName = template.Organization?.Name,
            CreatedAt = template.CreatedAt,
            UpdatedAt = template.UpdatedAt
        };
    }
}
