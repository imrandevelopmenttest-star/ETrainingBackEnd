using ELearning.API.Authorization;
using ELearning.Application.DTOs.CertificateTemplate;
using ELearning.Application.Services;
using ELearning.Core.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CertificateTemplatesController : ControllerBase
{
    private readonly ICertificateTemplateService _certificateTemplateService;

    public CertificateTemplatesController(ICertificateTemplateService certificateTemplateService)
    {
        _certificateTemplateService = certificateTemplateService;
    }

    private Guid? GetCurrentUserOrganizationId()
    {
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;

        // SuperAdmin can see all, others are limited to their organization
        if (currentUserRole == "SuperAdmin")
            return null;

        return currentUserOrgClaim != null ? Guid.Parse(currentUserOrgClaim) : null;
    }

    private bool IsSuperAdmin()
    {
        return User.FindFirst(ClaimTypes.Role)?.Value == "SuperAdmin";
    }

    [HttpGet]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetAll([FromQuery] string? type = null)
    {
        var organizationId = GetCurrentUserOrganizationId();

        IEnumerable<CertificateTemplateDto> templates;
        if (!string.IsNullOrEmpty(type))
        {
            templates = await _certificateTemplateService.GetByTypeAsync(type, organizationId);
        }
        else
        {
            templates = await _certificateTemplateService.GetAllAsync(organizationId);
        }

        return Ok(templates);
    }

    [HttpGet("{id}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var template = await _certificateTemplateService.GetByIdAsync(id);
        if (template == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && template.OrganizationId.HasValue && template.OrganizationId != userOrgId)
            return Forbid();

        return Ok(template);
    }

    [HttpGet("effective/{type}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetEffective(string type)
    {
        var organizationId = GetCurrentUserOrganizationId();
        var template = await _certificateTemplateService.GetEffectiveTemplateAsync(type, organizationId);

        if (template == null)
            return NotFound();

        return Ok(template);
    }

    [HttpGet("types")]
    [HasPermission("content.view")]
    public IActionResult GetCertificateTypes()
    {
        var types = new[]
        {
            CertificateTypes.Pass,
            CertificateTypes.Fail
        };

        return Ok(types);
    }

    [HttpPost]
    [HasPermission("content.create")]
    public async Task<IActionResult> Create([FromBody] CreateCertificateTemplateDto dto)
    {
        // Auto-assign organization for non-SuperAdmin users
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;

        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            dto.OrganizationId = Guid.Parse(currentUserOrgClaim);
        }

        // Only SuperAdmin can create system-wide templates (OrganizationId = null)
        if (!IsSuperAdmin() && dto.OrganizationId == null)
        {
            return Forbid();
        }

        try
        {
            var template = await _certificateTemplateService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = template.Id }, template);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCertificateTemplateDto dto)
    {
        var existingTemplate = await _certificateTemplateService.GetByIdAsync(id);
        if (existingTemplate == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingTemplate.OrganizationId.HasValue && existingTemplate.OrganizationId != userOrgId)
            return Forbid();

        // Only SuperAdmin can edit system-wide templates
        if (!IsSuperAdmin() && existingTemplate.OrganizationId == null)
            return Forbid();

        var template = await _certificateTemplateService.UpdateAsync(id, dto);
        return Ok(template);
    }

    [HttpDelete("{id}")]
    [HasPermission("content.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var existingTemplate = await _certificateTemplateService.GetByIdAsync(id);
        if (existingTemplate == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingTemplate.OrganizationId.HasValue && existingTemplate.OrganizationId != userOrgId)
            return Forbid();

        // Only SuperAdmin can delete system-wide templates
        if (!IsSuperAdmin() && existingTemplate.OrganizationId == null)
            return Forbid();

        try
        {
            var result = await _certificateTemplateService.DeleteAsync(id);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
