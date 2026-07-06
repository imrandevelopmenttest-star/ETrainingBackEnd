using ELearning.Application.DTOs.Folder;
using ELearning.Application.Services;
using ELearning.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FoldersController : ControllerBase
{
    private readonly IFolderService _folderService;

    public FoldersController(IFolderService folderService)
    {
        _folderService = folderService;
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

    [HttpGet]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetAll([FromQuery] Guid? organizationId = null)
    {
        // For non-SuperAdmin users, force filter by their organization
        var userOrgId = GetCurrentUserOrganizationId();
        var effectiveOrgId = userOrgId ?? organizationId;

        var folders = await _folderService.GetAllFoldersAsync(effectiveOrgId);
        return Ok(folders);
    }

    [HttpGet("organization/{organizationId}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetByOrganization(Guid organizationId)
    {
        // Verify access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && userOrgId.Value != organizationId)
            return Forbid();

        var folders = await _folderService.GetAllFoldersAsync(organizationId);
        return Ok(folders);
    }

    [HttpGet("{id}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var folder = await _folderService.GetFolderByIdAsync(id);
        if (folder == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && folder.OrganizationId != userOrgId.Value)
            return Forbid();

        return Ok(folder);
    }

    [HttpPost]
    [HasPermission("content.create")]
    public async Task<IActionResult> Create([FromBody] CreateFolderDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Guid? userId = userIdClaim != null ? Guid.Parse(userIdClaim) : null;

        // Auto-assign organization for non-SuperAdmin users
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            dto.OrganizationId = Guid.Parse(currentUserOrgClaim);
        }

        try
        {
            var folder = await _folderService.CreateFolderAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id = folder.Id }, folder);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateFolderDto dto)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var folder = await _folderService.UpdateFolderAsync(id, dto);
        return Ok(folder);
    }

    [HttpDelete("{id}")]
    [HasPermission("content.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var result = await _folderService.DeleteFolderAsync(id);
        return NoContent();
    }

    [HttpPost("{id}/publish")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Publish(Guid id)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var folder = await _folderService.PublishFolderAsync(id);
        return Ok(folder);
    }

    [HttpPost("{id}/archive")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Archive(Guid id)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var folder = await _folderService.ArchiveFolderAsync(id);
        return Ok(folder);
    }

    [HttpPost("{id}/trainings")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> AddTraining(Guid id, [FromBody] AddTrainingToFolderDto dto)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var folder = await _folderService.AddTrainingToFolderAsync(id, dto);
        return Ok(folder);
    }

    [HttpDelete("{id}/trainings/{trainingId}")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> RemoveTraining(Guid id, Guid trainingId)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var result = await _folderService.RemoveTrainingFromFolderAsync(id, trainingId);
        return NoContent();
    }

    [HttpPut("{id}/trainings/reorder")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> ReorderTrainings(Guid id, [FromBody] List<Guid> trainingIds)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var folder = await _folderService.ReorderTrainingsAsync(id, trainingIds);
        return Ok(folder);
    }

    [HttpPost("{id}/clone")]
    [HasPermission("content.create")]
    public async Task<IActionResult> CloneFolder(Guid id, [FromBody] CloneFolderRequest? request)
    {
        // Check organization access
        var existingFolder = await _folderService.GetFolderByIdAsync(id);
        if (existingFolder == null)
            return NotFound();

        var userOrgId = GetCurrentUserOrganizationId();
        if (userOrgId.HasValue && existingFolder.OrganizationId != userOrgId.Value)
            return Forbid();

        var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        Guid? userId = userIdClaim != null ? Guid.Parse(userIdClaim) : null;
        var userName = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;

        try
        {
            Dictionary<Guid, (string? Code, string Title)>? trainingData = request?.TrainingTitles?.ToDictionary(
                t => t.TrainingId,
                t => (t.NewCode, t.NewTitle));
            var clonedFolder = await _folderService.CloneFolderAsync(id, request?.NewTitle, userId, userName, trainingData);
            return Ok(new
            {
                clonedFolderId = clonedFolder.Id,
                title = clonedFolder.Title,
                message = "Folder cloned successfully"
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}

public class CloneFolderRequest
{
    public string? NewTitle { get; set; }
    public List<CloneTrainingTitleRequest>? TrainingTitles { get; set; }
}

public class CloneTrainingTitleRequest
{
    public Guid TrainingId { get; set; }
    public string? NewCode { get; set; }
    public string NewTitle { get; set; } = string.Empty;
}
