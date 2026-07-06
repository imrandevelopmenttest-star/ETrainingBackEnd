using ELearning.API.Authorization;
using ELearning.Application.DTOs.Document;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequestSizeLimit(104857600)] // 100MB
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService _documentService;

    public DocumentsController(IDocumentService documentService)
    {
        _documentService = documentService;
    }

    private Guid? GetCurrentUserOrganizationId()
    {
        var orgClaim = User.FindFirst("OrganizationId")?.Value;
        return orgClaim != null ? Guid.Parse(orgClaim) : null;
    }

    private bool IsSuperAdmin()
    {
        return User.FindFirst(ClaimTypes.Role)?.Value == "SuperAdmin";
    }

    [HttpGet]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetAll()
    {
        var organizationId = GetCurrentUserOrganizationId();
        var documents = await _documentService.GetAllDocumentsAsync(organizationId);
        return Ok(documents);
    }

    [HttpGet("{id}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var document = await _documentService.GetDocumentByIdAsync(id);
        if (document == null)
            return NotFound();

        return Ok(document);
    }

    [HttpPost]
    [HasPermission("content.create")]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = 104857600)] // 100MB
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] string? title, [FromForm] string? description, [FromForm] Guid? folderId)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");

        // Validate file type
        var allowedTypes = new[] {
            "application/pdf",
            "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/vnd.ms-excel",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "application/vnd.ms-powerpoint",
            "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            "text/plain",
            "text/csv"
        };

        if (!allowedTypes.Contains(file.ContentType.ToLower()))
            return BadRequest("Invalid file type. Only PDF, Word, Excel, PowerPoint, and text files are allowed.");

        // Validate file size (max 100MB)
        if (file.Length > 100 * 1024 * 1024)
            return BadRequest("File size exceeds 100MB limit");

        // Get organization from JWT claims
        var organizationId = GetCurrentUserOrganizationId();

        var dto = new CreateDocumentDto
        {
            Title = title ?? string.Empty,
            Description = description,
            FolderId = folderId,
            OrganizationId = organizationId
        };

        var document = await _documentService.UploadDocumentAsync(file, dto);
        return CreatedAtAction(nameof(GetById), new { id = document.Id }, document);
    }

    [HttpPut("{id}")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDocumentDto dto)
    {
        var document = await _documentService.UpdateDocumentAsync(id, dto);
        if (document == null)
            return NotFound();

        return Ok(document);
    }

    [HttpDelete("{id}")]
    [HasPermission("content.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        // First check if document exists
        var document = await _documentService.GetDocumentByIdAsync(id);
        if (document == null)
            return NotFound();

        // Check organization ownership (non-SuperAdmin can only delete their own organization's documents)
        var organizationId = GetCurrentUserOrganizationId();
        if (organizationId.HasValue && document.OrganizationId != organizationId.Value)
        {
            return Forbid();
        }

        var result = await _documentService.DeleteDocumentAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }
}
