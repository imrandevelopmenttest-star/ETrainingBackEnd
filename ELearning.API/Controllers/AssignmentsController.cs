using System.Security.Claims;
using ELearning.API.Authorization;
using ELearning.Application.DTOs.Assignment;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AssignmentsController : ControllerBase
{
    private readonly IAssignmentService _assignmentService;
    private readonly ILogger<AssignmentsController> _logger;

    public AssignmentsController(IAssignmentService assignmentService, ILogger<AssignmentsController> logger)
    {
        _assignmentService = assignmentService;
        _logger = logger;
    }

    [HttpPost("checklist")]
    [HasPermission("assignments.create")]
    public async Task<IActionResult> AssignChecklist([FromBody] AssignChecklistDto dto)
    {
        var result = await _assignmentService.AssignChecklistToUserAsync(dto);
        if (result == null)
            return BadRequest(new { message = "User or checklist not found" });

        return Ok(result);
    }

    [HttpPost("training")]
    [HasPermission("assignments.create")]
    public async Task<IActionResult> AssignTraining([FromBody] AssignTrainingDto dto)
    {
        var result = await _assignmentService.AssignTrainingToUserAsync(dto);
        if (result == null)
            return BadRequest(new { message = "User or training not found" });

        return Ok(result);
    }

    [HttpPost("bulk-training")]
    [HasPermission("assignments.create")]
    public async Task<IActionResult> BulkAssignTrainings([FromBody] BulkAssignTrainingDto? dto)
    {
        try
        {
            if (dto == null || dto.UserIds == null || dto.TrainingIds == null)
            {
                _logger.LogWarning("BulkAssignTrainings: Invalid request body - dto is null or has null properties");
                return BadRequest(new { message = "Invalid request body" });
            }

            _logger.LogInformation("BulkAssignTrainings: Received {UserCount} users and {TrainingCount} trainings",
                dto.UserIds.Count, dto.TrainingIds.Count);

            if (dto.UserIds.Count == 0 || dto.TrainingIds.Count == 0)
                return BadRequest(new { message = "Please select at least one user and one training" });

            if (!dto.DueDate.HasValue)
                return BadRequest(new { message = "Due date is required" });

            if (dto.DueDate.Value.Date <= DateTime.UtcNow.Date)
                return BadRequest(new { message = "Due date must be a future date" });

            var result = await _assignmentService.BulkAssignTrainingsAsync(dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "BulkAssignTrainings: Error occurred");
            return StatusCode(500, new { message = "An error occurred while processing the request", error = ex.Message });
        }
    }

    [HttpPost("bulk-folder")]
    [HasPermission("assignments.create")]
    public async Task<IActionResult> BulkAssignFolders([FromBody] BulkAssignFolderDto? dto)
    {
        try
        {
            if (dto == null || dto.UserIds == null || dto.FolderIds == null)
            {
                _logger.LogWarning("BulkAssignFolders: Invalid request body - dto is null or has null properties");
                return BadRequest(new { message = "Invalid request body" });
            }

            _logger.LogInformation("BulkAssignFolders: Received {UserCount} users and {FolderCount} folders",
                dto.UserIds.Count, dto.FolderIds.Count);

            if (dto.UserIds.Count == 0 || dto.FolderIds.Count == 0)
                return BadRequest(new { message = "Please select at least one user and one folder" });

            if (!dto.DueDate.HasValue)
                return BadRequest(new { message = "Due date is required" });

            if (dto.DueDate.Value.Date <= DateTime.UtcNow.Date)
                return BadRequest(new { message = "Due date must be a future date" });

            var result = await _assignmentService.BulkAssignFoldersAsync(dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "BulkAssignFolders: Error occurred");
            return StatusCode(500, new { message = "An error occurred while processing the request", error = ex.Message });
        }
    }

    [HttpGet("trainings")]
    [HasPermission("assignments.view")]
    public async Task<IActionResult> GetAllTrainingAssignments([FromQuery] Guid? organizationId = null)
    {
        // Get organization from current user if not SuperAdmin
        var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;

        Guid? effectiveOrgId = organizationId;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            effectiveOrgId = Guid.Parse(currentUserOrgClaim);
        }

        var assignments = await _assignmentService.GetAllTrainingAssignmentsAsync(effectiveOrgId);
        return Ok(assignments);
    }

    [HttpGet("folders")]
    [HasPermission("assignments.view")]
    public async Task<IActionResult> GetAllFolderAssignments([FromQuery] Guid? organizationId = null)
    {
        // Get organization from current user if not SuperAdmin
        var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;

        Guid? effectiveOrgId = organizationId;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            effectiveOrgId = Guid.Parse(currentUserOrgClaim);
        }

        var assignments = await _assignmentService.GetAllFolderAssignmentsAsync(effectiveOrgId);
        return Ok(assignments);
    }

    [HttpGet("user/{userId}/checklists")]
    [HasPermission("assignments.view")]
    public async Task<IActionResult> GetUserChecklists(Guid userId)
    {
        var checklists = await _assignmentService.GetUserChecklistsAsync(userId);
        return Ok(checklists);
    }

    [HttpGet("user/{userId}/trainings")]
    [HasPermission("assignments.view")]
    public async Task<IActionResult> GetUserTrainings(Guid userId)
    {
        var trainings = await _assignmentService.GetUserTrainingsAsync(userId);
        return Ok(trainings);
    }

    [HttpGet("my/checklists")]
    public async Task<IActionResult> GetMyChecklists()
    {
        var userId = GetCurrentUserId();
        var checklists = await _assignmentService.GetUserChecklistsAsync(userId);
        return Ok(checklists);
    }

    [HttpGet("my/trainings")]
    public async Task<IActionResult> GetMyTrainings()
    {
        var userId = GetCurrentUserId();
        var trainings = await _assignmentService.GetUserTrainingsAsync(userId);
        return Ok(trainings);
    }

    [HttpGet("my/folders")]
    public async Task<IActionResult> GetMyFolders()
    {
        var userId = GetCurrentUserId();
        var folders = await _assignmentService.GetUserFoldersAsync(userId);
        return Ok(folders);
    }

    [HttpGet("checklist/{checklistId}/assignments")]
    [HasPermission("assignments.view")]
    public async Task<IActionResult> GetChecklistAssignments(Guid checklistId)
    {
        var assignments = await _assignmentService.GetChecklistAssignmentsAsync(checklistId);
        return Ok(assignments);
    }

    [HttpGet("training/{id}")]
    public async Task<IActionResult> GetUserTrainingById(Guid id)
    {
        var training = await _assignmentService.GetUserTrainingByIdAsync(id);
        if (training == null)
            return NotFound();

        return Ok(training);
    }

    [HttpGet("folder/{userFolderId}/trainings")]
    public async Task<IActionResult> GetFolderTrainings(Guid userFolderId)
    {
        var trainings = await _assignmentService.GetTrainingsByFolderAssignmentAsync(userFolderId);
        return Ok(trainings);
    }

    [HttpDelete("training/{id}")]
    [HasPermission("assignments.delete")]
    public async Task<IActionResult> UnassignTraining(Guid id)
    {
        var result = await _assignmentService.UnassignTrainingAsync(id);
        if (!result)
            return NotFound(new { message = "Training assignment not found" });

        return Ok(new { message = "Training unassigned successfully" });
    }

    [HttpDelete("folder/{id}")]
    [HasPermission("assignments.delete")]
    public async Task<IActionResult> UnassignFolder(Guid id)
    {
        var result = await _assignmentService.UnassignFolderAsync(id);
        if (!result)
            return NotFound(new { message = "Folder assignment not found" });

        return Ok(new { message = "Folder unassigned successfully" });
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}
