using ELearning.Application.DTOs.Organization;
using ELearning.Core.Entities;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class OrganizationService : IOrganizationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _context;

    public OrganizationService(IUnitOfWork unitOfWork, AppDbContext context)
    {
        _unitOfWork = unitOfWork;
        _context = context;
    }

    private async Task CloneSystemTemplatesForOrganizationAsync(Guid organizationId)
    {
        // Clone all system-wide email templates (where OrganizationId is null)
        var systemEmailTemplates = await _context.EmailTemplates
            .Where(e => e.OrganizationId == null)
            .ToListAsync();

        foreach (var template in systemEmailTemplates)
        {
            var clonedTemplate = new EmailTemplate
            {
                Id = Guid.NewGuid(),
                Name = template.Name,
                Subject = template.Subject,
                Body = template.Body,
                Type = template.Type,
                Description = template.Description,
                IsActive = template.IsActive,
                IsDefault = false, // Organization-specific templates are not defaults
                OrganizationId = organizationId
            };
            await _context.EmailTemplates.AddAsync(clonedTemplate);
        }

        // Clone all system-wide certificate templates (where OrganizationId is null)
        var systemCertificateTemplates = await _context.CertificateTemplates
            .Where(c => c.OrganizationId == null)
            .ToListAsync();

        foreach (var template in systemCertificateTemplates)
        {
            var clonedTemplate = new CertificateTemplate
            {
                Id = Guid.NewGuid(),
                Name = template.Name,
                Type = template.Type,
                HtmlContent = template.HtmlContent,
                Description = template.Description,
                IsActive = template.IsActive,
                IsDefault = false, // Organization-specific templates are not defaults
                OrganizationId = organizationId
            };
            await _context.CertificateTemplates.AddAsync(clonedTemplate);
        }

        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<OrganizationDto>> GetAllOrganizationsAsync()
    {
        var organizations = await _context.Organizations
            .Include(o => o.Users)
            .Include(o => o.Folders)
            .ToListAsync();

        return organizations.Select(MapToDto);
    }

    public async Task<OrganizationDto?> GetOrganizationByIdAsync(Guid id)
    {
        var organization = await _context.Organizations
            .Include(o => o.Users)
            .Include(o => o.Folders)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (organization == null) return null;

        return MapToDto(organization);
    }

    public async Task<OrganizationDto> CreateOrganizationAsync(CreateOrganizationDto dto)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var organization = new Organization
            {
                Name = dto.Name,
                Description = dto.Description,
                LogoUrl = dto.LogoUrl,
                IsActive = true
            };

            await _unitOfWork.Organizations.AddAsync(organization);
            await _unitOfWork.SaveChangesAsync();

            // Clone all system-wide email and certificate templates for the new organization
            await CloneSystemTemplatesForOrganizationAsync(organization.Id);

            await transaction.CommitAsync();

            return MapToDto(organization);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<OrganizationDto?> UpdateOrganizationAsync(Guid id, UpdateOrganizationDto dto)
    {
        var organization = await _unitOfWork.Organizations.GetByIdAsync(id);
        if (organization == null) return null;

        if (dto.Name != null) organization.Name = dto.Name;
        if (dto.Description != null) organization.Description = dto.Description;
        if (dto.LogoUrl != null) organization.LogoUrl = dto.LogoUrl;

        // If IsActive status is changing, also update all related entities
        if (dto.IsActive.HasValue && organization.IsActive != dto.IsActive.Value)
        {
            organization.IsActive = dto.IsActive.Value;
            await UpdateRelatedEntitiesStatusAsync(id, dto.IsActive.Value);
        }

        _unitOfWork.Organizations.Update(organization);
        await _unitOfWork.SaveChangesAsync();

        return await GetOrganizationByIdAsync(id);
    }

    private async Task UpdateRelatedEntitiesStatusAsync(Guid organizationId, bool isActive)
    {
        // Update all users in the organization
        var users = await _context.Users
            .Where(u => u.OrganizationId == organizationId)
            .ToListAsync();
        foreach (var user in users)
        {
            user.IsActive = isActive;
        }

        // Update all folders in the organization
        var folders = await _context.Folders
            .Where(f => f.OrganizationId == organizationId)
            .ToListAsync();
        foreach (var folder in folders)
        {
            folder.IsActive = isActive;
        }

        // Update all trainings in the organization
        var trainings = await _context.Trainings
            .Where(t => t.OrganizationId == organizationId)
            .ToListAsync();
        foreach (var training in trainings)
        {
            training.IsActive = isActive;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<bool> DeleteOrganizationAsync(Guid id)
    {
        var organization = await _context.Organizations
            .Include(o => o.Users)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (organization == null) return false;

        // Check if organization has users
        if (organization.Users.Any())
        {
            throw new InvalidOperationException("Cannot delete organization with existing users");
        }

        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Delete organization-specific email templates
            var emailTemplates = await _context.EmailTemplates
                .Where(e => e.OrganizationId == id)
                .ToListAsync();
            _context.EmailTemplates.RemoveRange(emailTemplates);

            // Delete organization-specific certificate templates
            var certificateTemplates = await _context.CertificateTemplates
                .Where(c => c.OrganizationId == id)
                .ToListAsync();
            _context.CertificateTemplates.RemoveRange(certificateTemplates);

            _unitOfWork.Organizations.Remove(organization);
            await _unitOfWork.SaveChangesAsync();

            await transaction.CommitAsync();
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static OrganizationDto MapToDto(Organization organization)
    {
        return new OrganizationDto
        {
            Id = organization.Id,
            Name = organization.Name,
            Description = organization.Description,
            LogoUrl = organization.LogoUrl,
            IsActive = organization.IsActive,
            CreatedAt = organization.CreatedAt,
            UserCount = organization.Users?.Count ?? 0,
            FolderCount = organization.Folders?.Count ?? 0
        };
    }
}
