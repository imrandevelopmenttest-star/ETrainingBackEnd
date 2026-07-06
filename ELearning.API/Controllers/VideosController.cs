using ELearning.API.Authorization;
using ELearning.Application.DTOs.Video;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[RequestSizeLimit(524288000)] // 500MB
public class VideosController : ControllerBase
{
    private readonly IVideoService _videoService;

    public VideosController(IVideoService videoService)
    {
        _videoService = videoService;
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
        var videos = await _videoService.GetAllVideosAsync(organizationId);
        return Ok(videos);
    }

    [HttpGet("{id}")]
    [HasPermission("content.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var video = await _videoService.GetVideoByIdAsync(id);
        if (video == null)
            return NotFound();

        return Ok(video);
    }

    [HttpPost]
    [HasPermission("content.create")]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = 524288000)] // 500MB
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] string? title, [FromForm] string? description, [FromForm] Guid? folderId)
    {
        if (file == null || file.Length == 0)
            return BadRequest("No file uploaded");

        // Validate file type
        var allowedTypes = new[] { "video/mp4", "video/webm", "video/ogg", "video/mpeg", "video/quicktime" };
        if (!allowedTypes.Contains(file.ContentType.ToLower()))
            return BadRequest("Invalid file type. Only video files are allowed.");

        // Validate file size (max 500MB)
        if (file.Length > 500 * 1024 * 1024)
            return BadRequest("File size exceeds 500MB limit");

        // Get organization from JWT claims
        var organizationId = GetCurrentUserOrganizationId();

        var dto = new CreateVideoDto
        {
            Title = title ?? string.Empty,
            Description = description,
            FolderId = folderId,
            OrganizationId = organizationId
        };

        var video = await _videoService.UploadVideoAsync(file, dto);
        return CreatedAtAction(nameof(GetById), new { id = video.Id }, video);
    }

    [HttpPut("{id}")]
    [HasPermission("content.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateVideoDto dto)
    {
        var video = await _videoService.UpdateVideoAsync(id, dto);
        if (video == null)
            return NotFound();

        return Ok(video);
    }

    [HttpDelete("{id}")]
    [HasPermission("content.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        // First check if video exists
        var video = await _videoService.GetVideoByIdAsync(id);
        if (video == null)
            return NotFound();

        // Check organization ownership (non-SuperAdmin can only delete their own organization's videos)
        var organizationId = GetCurrentUserOrganizationId();
        if (organizationId.HasValue && video.OrganizationId != organizationId.Value)
        {
            return Forbid();
        }

        var result = await _videoService.DeleteVideoAsync(id);
        if (!result)
            return NotFound();

        return NoContent();
    }
}
