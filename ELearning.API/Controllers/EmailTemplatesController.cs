using ELearning.API.Authorization;
using ELearning.Application.DTOs.EmailTemplate;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmailTemplatesController : ControllerBase
{
    private readonly IEmailTemplateService _emailTemplateService;

    public EmailTemplatesController(IEmailTemplateService emailTemplateService)
    {
        _emailTemplateService = emailTemplateService;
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

        IEnumerable<EmailTemplateDto> templates;
        if (!string.IsNullOrEmpty(type))
        {
            templates = await _emailTemplateService.GetByTypeAsync(type, organizationId);
        }
        else
        {
            templates = await _emailTemplateService.GetAllAsync(organizationId);
        }

        return Ok(templates);
    }

    [HttpGet("{id}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var template = await _emailTemplateService.GetByIdAsync(id);
        if (template == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && template.OrganizationId.HasValue && template.OrganizationId != userOrgId)
            return Forbid();

        return Ok(template);
    }

    [HttpGet("by-name/{name}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetByName(string name)
    {
        var organizationId = GetCurrentUserOrganizationId();
        var template = await _emailTemplateService.GetEffectiveTemplateAsync(name, organizationId);

        if (template == null)
            return NotFound();

        return Ok(template);
    }

    [HttpGet("types")]
    [HasPermission("content.view")]
    public IActionResult GetTemplateTypes()
    {
        var types = new[]
        {
            EmailTemplateTypes.Welcome,
            EmailTemplateTypes.PasswordReset,
            EmailTemplateTypes.TrainingAssignment,
            EmailTemplateTypes.TrainingCompletion,
            EmailTemplateTypes.TrainingReminder,
            EmailTemplateTypes.ChecklistAssignment,
            EmailTemplateTypes.ChecklistCompletion,
            EmailTemplateTypes.AccountActivation,
            EmailTemplateTypes.AccountDeactivation,
            EmailTemplateTypes.FolderAssignment
        };

        return Ok(types);
    }

    [HttpPost]
    [HasPermission("content.create")]
    public async Task<IActionResult> Create([FromBody] CreateEmailTemplateDto dto)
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
            var template = await _emailTemplateService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = template.Id }, template);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEmailTemplateDto dto)
    {
        var existingTemplate = await _emailTemplateService.GetByIdAsync(id);
        if (existingTemplate == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingTemplate.OrganizationId.HasValue && existingTemplate.OrganizationId != userOrgId)
            return Forbid();

        // Only SuperAdmin can edit system-wide templates
        if (!IsSuperAdmin() && existingTemplate.OrganizationId == null)
            return Forbid();

        var template = await _emailTemplateService.UpdateAsync(id, dto);
        return Ok(template);
    }

    [HttpDelete("{id}")]
    [HasPermission("content.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var existingTemplate = await _emailTemplateService.GetByIdAsync(id);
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
            var result = await _emailTemplateService.DeleteAsync(id);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
