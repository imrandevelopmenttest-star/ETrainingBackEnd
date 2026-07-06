using ELearning.Application.DTOs.CertificateTemplate;
using ELearning.Core.Entities;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class CertificateTemplateService : ICertificateTemplateService
{
    private readonly AppDbContext _context;

    public CertificateTemplateService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<CertificateTemplateDto>> GetAllAsync(Guid? organizationId = null)
    {
        var query = _context.CertificateTemplates
            .Include(c => c.Organization)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            // Only show organization-specific templates (each org has its own cloned copies)
            query = query.Where(c => c.OrganizationId == organizationId.Value);
        }

        var templates = await query.OrderBy(c => c.Type).ThenBy(c => c.Name).ToListAsync();
        return templates.Select(MapToDto);
    }

    public async Task<IEnumerable<CertificateTemplateDto>> GetByTypeAsync(string type, Guid? organizationId = null)
    {
        var query = _context.CertificateTemplates
            .Include(c => c.Organization)
            .Where(c => c.Type == type);

        if (organizationId.HasValue)
        {
            // Only show organization-specific templates
            query = query.Where(c => c.OrganizationId == organizationId.Value);
        }

        var templates = await query.OrderBy(c => c.Name).ToListAsync();
        return templates.Select(MapToDto);
    }

    public async Task<CertificateTemplateDto?> GetByIdAsync(Guid id)
    {
        var template = await _context.CertificateTemplates
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == id);

        return template != null ? MapToDto(template) : null;
    }

    public async Task<CertificateTemplateDto?> GetEffectiveTemplateAsync(string type, Guid? organizationId)
    {
        // First try to find organization-specific template
        if (organizationId.HasValue)
        {
            var orgTemplate = await _context.CertificateTemplates
                .Include(c => c.Organization)
                .Where(c => c.Type == type && c.OrganizationId == organizationId.Value && c.IsActive)
                .FirstOrDefaultAsync();

            if (orgTemplate != null)
                return MapToDto(orgTemplate);
        }

        // Fall back to system default template
        var defaultTemplate = await _context.CertificateTemplates
            .Include(c => c.Organization)
            .Where(c => c.Type == type && c.OrganizationId == null && c.IsActive)
            .FirstOrDefaultAsync();

        return defaultTemplate != null ? MapToDto(defaultTemplate) : null;
    }

    public async Task<CertificateTemplateDto> CreateAsync(CreateCertificateTemplateDto dto)
    {
        // Check for duplicate name within the same organization and type
        var existingTemplate = await _context.CertificateTemplates
            .AnyAsync(c => c.Name == dto.Name && c.OrganizationId == dto.OrganizationId);

        if (existingTemplate)
            throw new InvalidOperationException($"A certificate template with name '{dto.Name}' already exists for this organization.");

        var template = new CertificateTemplate
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Type = dto.Type,
            HtmlContent = dto.HtmlContent,
            Description = dto.Description,
            IsActive = dto.IsActive,
            IsDefault = dto.OrganizationId == null, // System templates are defaults
            OrganizationId = dto.OrganizationId
        };

        await _context.CertificateTemplates.AddAsync(template);
        await _context.SaveChangesAsync();

        // Reload with organization
        var created = await _context.CertificateTemplates
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == template.Id);

        return MapToDto(created!);
    }

    public async Task<CertificateTemplateDto?> UpdateAsync(Guid id, UpdateCertificateTemplateDto dto)
    {
        var template = await _context.CertificateTemplates
            .Include(c => c.Organization)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (template == null)
            return null;

        if (dto.Name != null) template.Name = dto.Name;
        if (dto.Type != null) template.Type = dto.Type;
        if (dto.HtmlContent != null) template.HtmlContent = dto.HtmlContent;
        if (dto.Description != null) template.Description = dto.Description;
        if (dto.IsActive.HasValue) template.IsActive = dto.IsActive.Value;

        template.UpdatedAt = DateTime.UtcNow;

        _context.CertificateTemplates.Update(template);
        await _context.SaveChangesAsync();

        return MapToDto(template);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var template = await _context.CertificateTemplates.FindAsync(id);
        if (template == null)
            return false;

        // Prevent deletion of system default templates
        if (template.IsDefault && template.OrganizationId == null)
            throw new InvalidOperationException("Cannot delete system default certificate templates.");

        _context.CertificateTemplates.Remove(template);
        await _context.SaveChangesAsync();
        return true;
    }

    private static CertificateTemplateDto MapToDto(CertificateTemplate template)
    {
        return new CertificateTemplateDto
        {
            Id = template.Id,
            Name = template.Name,
            Type = template.Type,
            HtmlContent = template.HtmlContent,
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
