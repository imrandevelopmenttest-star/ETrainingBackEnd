using ELearning.API.Authorization;
using ELearning.Application.DTOs.Training;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TrainingsController : ControllerBase
{
    private readonly ITrainingService _trainingService;

    public TrainingsController(ITrainingService trainingService)
    {
        _trainingService = trainingService;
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

    private (Guid? userId, string? userName) GetCurrentUserInfo()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = User.FindFirst(ClaimTypes.Name)?.Value;

        Guid? userId = userIdClaim != null ? Guid.Parse(userIdClaim) : null;
        return (userId, userName);
    }

    [HttpGet]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetAll()
    {
        var organizationId = GetCurrentUserOrganizationId();
        var trainings = await _trainingService.GetAllTrainingsAsync(organizationId);
        return Ok(trainings);
    }

    [HttpGet("folder/{folderId}")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetByFolderId(Guid folderId)
    {
        var trainings = await _trainingService.GetTrainingsByFolderIdAsync(folderId);
        return Ok(trainings);
    }

    [HttpGet("{id}")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var training = await _trainingService.GetTrainingByIdAsync(id);
        if (training == null)
            return NotFound();

        return Ok(training);
    }

    [HttpPost]
    [HasPermission("trainings.create")]
    public async Task<IActionResult> Create([FromBody] CreateTrainingDto dto)
    {
        // Auto-assign organization for non-SuperAdmin users
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            dto.OrganizationId = Guid.Parse(currentUserOrgClaim);
        }

        // Set audit fields
        var (userId, userName) = GetCurrentUserInfo();
        dto.CreatedById = userId;
        dto.CreatedByName = userName;

        try
        {
            var training = await _trainingService.CreateTrainingAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = training.Id }, training);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTrainingDto dto)
    {
        // Set audit fields
        var (userId, userName) = GetCurrentUserInfo();
        dto.UpdatedById = userId;
        dto.UpdatedByName = userName;

        try
        {
            var training = await _trainingService.UpdateTrainingAsync(id, dto);
            if (training == null)
                return NotFound();

            return Ok(training);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [HasPermission("trainings.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _trainingService.DeleteTrainingAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }

    // Sections
    [HttpGet("{trainingId}/sections")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetSections(Guid trainingId)
    {
        var sections = await _trainingService.GetSectionsByTrainingIdAsync(trainingId);
        return Ok(sections);
    }

    [HttpGet("sections/{id}")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetSection(Guid id)
    {
        var section = await _trainingService.GetSectionByIdAsync(id);
        if (section == null)
            return NotFound();

        return Ok(section);
    }

    [HttpPost("{trainingId}/sections")]
    [HasPermission("trainings.create")]
    public async Task<IActionResult> CreateSection(Guid trainingId, [FromBody] CreateSectionDto dto)
    {
        try
        {
            // Set audit fields
            var (userId, userName) = GetCurrentUserInfo();
            dto.CreatedById = userId;
            dto.CreatedByName = userName;

            var section = await _trainingService.CreateSectionAsync(trainingId, dto);
            return CreatedAtAction(nameof(GetSection), new { id = section.Id }, section);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("sections/{id}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> UpdateSection(Guid id, [FromBody] UpdateSectionDto dto)
    {
        try
        {
            // Set audit fields
            var (userId, userName) = GetCurrentUserInfo();
            dto.UpdatedById = userId;
            dto.UpdatedByName = userName;

            var section = await _trainingService.UpdateSectionAsync(id, dto);
            if (section == null)
                return NotFound();

            return Ok(section);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("sections/{id}")]
    [HasPermission("trainings.delete")]
    public async Task<IActionResult> DeleteSection(Guid id)
    {
        var result = await _trainingService.DeleteSectionAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }

    // Questions
    [HttpGet("sections/{sectionId}/questions")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetQuestions(Guid sectionId)
    {
        var questions = await _trainingService.GetQuestionsBySectionIdAsync(sectionId);
        return Ok(questions);
    }

    [HttpGet("questions/{id}")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetQuestion(Guid id)
    {
        var question = await _trainingService.GetQuestionByIdAsync(id);
        if (question == null)
            return NotFound();

        return Ok(question);
    }

    [HttpPost("sections/{sectionId}/questions")]
    [HasPermission("trainings.create")]
    public async Task<IActionResult> CreateQuestion(Guid sectionId, [FromBody] CreateQuestionDto dto)
    {
        // Auto-assign organization from JWT claims
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        if (currentUserOrgClaim != null)
        {
            dto.OrganizationId = Guid.Parse(currentUserOrgClaim);
        }

        var question = await _trainingService.CreateQuestionAsync(sectionId, dto);
        return CreatedAtAction(nameof(GetQuestion), new { id = question.Id }, question);
    }

    [HttpPost("questions")]
    [HasPermission("trainings.create")]
    public async Task<IActionResult> CreateQuestionWithoutSection([FromBody] CreateQuestionDto dto)
    {
        // Get organization from JWT claims
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;

        // Organization users: always use their organization
        if (currentUserOrgClaim != null)
        {
            dto.OrganizationId = Guid.Parse(currentUserOrgClaim);
        }
        // SuperAdmin users: can use the organizationId provided in request body
        // (dto.OrganizationId remains as-is from request)

        // Validate: OrganizationId is required for Full Bank questions
        if (!dto.OrganizationId.HasValue)
        {
            return BadRequest(new { message = "OrganizationId is required. Please log in as an organization user or provide organizationId in the request." });
        }

        var question = await _trainingService.CreateQuestionAsync(null, dto);
        return CreatedAtAction(nameof(GetQuestion), new { id = question.Id }, question);
    }

    [HttpGet("questions")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetAllQuestions()
    {
        var organizationId = GetCurrentUserOrganizationId();
        var questions = await _trainingService.GetAllQuestionsAsync(organizationId);
        return Ok(questions);
    }

    [HttpGet("{trainingId}/questions")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetQuestionsByTrainingId(Guid trainingId)
    {
        var questions = await _trainingService.GetQuestionsByTrainingIdAsync(trainingId);
        return Ok(questions);
    }

    [HttpPost("sections/{sectionId}/copy-question/{questionId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> CopyQuestionToSection(Guid sectionId, Guid questionId)
    {
        try
        {
            // Get the section to find the training ID
            var section = await _trainingService.GetSectionByIdAsync(sectionId);
            if (section == null)
                return NotFound(new { message = "Section not found" });

            var question = await _trainingService.CopyQuestionToSectionAsync(questionId, sectionId, section.TrainingId);
            return Ok(question);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("questions/{id}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> UpdateQuestion(Guid id, [FromBody] UpdateQuestionDto dto)
    {
        var question = await _trainingService.UpdateQuestionAsync(id, dto);
        if (question == null)
            return NotFound();

        return Ok(question);
    }

    [HttpDelete("questions/{id}")]
    [HasPermission("trainings.delete")]
    public async Task<IActionResult> DeleteQuestion(Guid id)
    {
        var result = await _trainingService.DeleteQuestionAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }

    // Answers
    [HttpPost("questions/{questionId}/answers")]
    [HasPermission("trainings.create")]
    public async Task<IActionResult> AddAnswer(Guid questionId, [FromBody] CreateAnswerDto dto)
    {
        var answer = await _trainingService.AddAnswerAsync(questionId, dto);
        return Ok(answer);
    }

    [HttpPut("answers/{id}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> UpdateAnswer(Guid id, [FromBody] UpdateAnswerDto dto)
    {
        var answer = await _trainingService.UpdateAnswerAsync(id, dto);
        if (answer == null)
            return NotFound();

        return Ok(answer);
    }

    [HttpDelete("answers/{id}")]
    [HasPermission("trainings.delete")]
    public async Task<IActionResult> DeleteAnswer(Guid id)
    {
        var result = await _trainingService.DeleteAnswerAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }

    // Section Questions (many-to-many)
    [HttpGet("sections/{sectionId}/section-questions")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetSectionQuestions(Guid sectionId)
    {
        var questions = await _trainingService.GetSectionQuestionsAsync(sectionId);
        return Ok(questions);
    }

    [HttpPost("sections/{sectionId}/questions/{questionId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> AddQuestionToSection(Guid sectionId, Guid questionId)
    {
        var result = await _trainingService.AddQuestionToSectionAsync(sectionId, questionId);
        if (!result)
            return Conflict(new { message = "Question already exists in this section" });

        return Ok(new { message = "Question added to section" });
    }

    [HttpDelete("sections/{sectionId}/questions/{questionId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> RemoveQuestionFromSection(Guid sectionId, Guid questionId)
    {
        var result = await _trainingService.RemoveQuestionFromSectionAsync(sectionId, questionId);
        if (!result)
            return NotFound();

        return NoContent();
    }

    [HttpGet("sections/{sectionId}/questions/{questionId}/exists")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> CheckQuestionInSection(Guid sectionId, Guid questionId)
    {
        var exists = await _trainingService.IsQuestionInSectionAsync(sectionId, questionId);
        return Ok(new { exists });
    }

    [HttpPost("sections/{sectionId}/reorder-questions")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> ReorderSectionQuestions(Guid sectionId, [FromBody] ReorderRequest request)
    {
        await _trainingService.ReorderSectionQuestionsAsync(sectionId, request.ItemIds);
        return NoContent();
    }

    // Section Videos
    [HttpGet("sections/{sectionId}/videos")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetSectionVideos(Guid sectionId)
    {
        var videos = await _trainingService.GetSectionVideosAsync(sectionId);
        return Ok(videos);
    }

    [HttpPost("sections/{sectionId}/videos/{videoId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> AddVideoToSection(Guid sectionId, Guid videoId)
    {
        var result = await _trainingService.AddVideoToSectionAsync(sectionId, videoId);
        if (!result)
            return Conflict(new { message = "Video already exists in this section" });

        return Ok(new { message = "Video added to section" });
    }

    [HttpPost("sections/{sectionId}/copy-video/{videoId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> CopyVideoToSection(Guid sectionId, Guid videoId)
    {
        try
        {
            // Get the section to find the training ID
            var section = await _trainingService.GetSectionByIdAsync(sectionId);
            if (section == null)
                return NotFound(new { message = "Section not found" });

            var video = await _trainingService.CopyVideoToSectionAsync(videoId, sectionId, section.TrainingId);
            return Ok(video);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("sections/{sectionId}/videos/{videoId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> RemoveVideoFromSection(Guid sectionId, Guid videoId)
    {
        var result = await _trainingService.RemoveVideoFromSectionAsync(sectionId, videoId);
        if (!result)
            return NotFound();

        return NoContent();
    }

    [HttpPost("sections/{sectionId}/reorder-videos")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> ReorderSectionVideos(Guid sectionId, [FromBody] ReorderRequest request)
    {
        await _trainingService.ReorderSectionVideosAsync(sectionId, request.ItemIds);
        return NoContent();
    }

    // Section Documents
    [HttpGet("sections/{sectionId}/documents")]
    [HasPermission("trainings.view")]
    public async Task<IActionResult> GetSectionDocuments(Guid sectionId)
    {
        var documents = await _trainingService.GetSectionDocumentsAsync(sectionId);
        return Ok(documents);
    }

    [HttpPost("sections/{sectionId}/documents/{documentId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> AddDocumentToSection(Guid sectionId, Guid documentId)
    {
        var result = await _trainingService.AddDocumentToSectionAsync(sectionId, documentId);
        if (!result)
            return Conflict(new { message = "Document already exists in this section" });

        return Ok(new { message = "Document added to section" });
    }

    [HttpPost("sections/{sectionId}/copy-document/{documentId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> CopyDocumentToSection(Guid sectionId, Guid documentId)
    {
        try
        {
            // Get the section to find the training ID
            var section = await _trainingService.GetSectionByIdAsync(sectionId);
            if (section == null)
                return NotFound(new { message = "Section not found" });

            var document = await _trainingService.CopyDocumentToSectionAsync(documentId, sectionId, section.TrainingId);
            return Ok(document);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpDelete("sections/{sectionId}/documents/{documentId}")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> RemoveDocumentFromSection(Guid sectionId, Guid documentId)
    {
        var result = await _trainingService.RemoveDocumentFromSectionAsync(sectionId, documentId);
        if (!result)
            return NotFound();

        return NoContent();
    }

    [HttpPost("sections/{sectionId}/reorder-documents")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> ReorderSectionDocuments(Guid sectionId, [FromBody] ReorderRequest request)
    {
        await _trainingService.ReorderSectionDocumentsAsync(sectionId, request.ItemIds);
        return NoContent();
    }

    [HttpPost("sections/{sectionId}/reorder-items")]
    [HasPermission("trainings.edit")]
    public async Task<IActionResult> ReorderSectionItems(Guid sectionId, [FromBody] ReorderItemsRequest request)
    {
        var items = request.Items.Select(i => new ELearning.Application.Services.SectionItemOrder
        {
            Id = i.Id,
            Type = i.Type,
            OrderIndex = i.OrderIndex
        }).ToList();
        await _trainingService.ReorderSectionItemsAsync(sectionId, items);
        return NoContent();
    }

    [HttpPost("{id}/clone")]
    [HasPermission("trainings.create")]
    public async Task<IActionResult> CloneTraining(Guid id, [FromBody] CloneTrainingRequest? request)
    {
        var (userId, userName) = GetCurrentUserInfo();

        try
        {
            var clonedTraining = await _trainingService.CloneTrainingAsync(id, request?.NewTitle, request?.OrganizationId, request?.NewCode, createdById: userId, createdByName: userName);
            return Ok(new
            {
                clonedTrainingId = clonedTraining.Id,
                title = clonedTraining.Title,
                message = "Training cloned successfully"
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}

public class ReorderRequest
{
    public List<Guid> ItemIds { get; set; } = new();
}

public class ReorderItemsRequest
{
    public List<ReorderItem> Items { get; set; } = new();
}

public class ReorderItem
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
}

public class CloneTrainingRequest
{
    public string? NewCode { get; set; }
    public string? NewTitle { get; set; }
    public Guid? OrganizationId { get; set; }
}
