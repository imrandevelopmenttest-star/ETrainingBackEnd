using System.Security.Claims;
using ELearning.Application.DTOs.Attempt;
using ELearning.Application.Services;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttemptsController : ControllerBase
{
    private readonly IAttemptService _attemptService;
    private readonly AppDbContext _context;

    public AttemptsController(IAttemptService attemptService, AppDbContext context)
    {
        _attemptService = attemptService;
        _context = context;
    }

    [HttpPost("start/{userTrainingId}")]
    public async Task<IActionResult> StartAttempt(Guid userTrainingId)
    {
        var attempt = await _attemptService.StartAttemptAsync(userTrainingId);
        if (attempt == null)
            return BadRequest(new { message = "Could not start attempt" });

        return Ok(attempt);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetAttempt(Guid id, [FromQuery] int? sectionIndex = null)
    {
        var attempt = await _attemptService.GetAttemptAsync(id, sectionIndex);
        if (attempt == null)
            return NotFound();

        return Ok(attempt);
    }

    [HttpGet("{id}/resume")]
    public async Task<IActionResult> ResumeAttempt(Guid id)
    {
        var attempt = await _attemptService.ResumeAttemptAsync(id);
        if (attempt == null)
            return BadRequest(new { message = "Cannot resume attempt - may be completed or timed out" });

        return Ok(attempt);
    }

    [HttpPost("{attemptId}/section/{sectionId}/start")]
    public async Task<IActionResult> StartSection(Guid attemptId, Guid sectionId)
    {
        var sectionAttempt = await _attemptService.StartSectionAsync(attemptId, sectionId);
        if (sectionAttempt == null)
            return NotFound();

        return Ok(sectionAttempt);
    }

    [HttpPost("submit-section")]
    public async Task<IActionResult> SubmitSection([FromBody] SubmitSectionDto dto)
    {
        try
        {
            var result = await _attemptService.SubmitSectionAsync(dto);
            if (!result)
                return BadRequest(new { message = "Could not submit section" });

            return Ok(new { message = "Section submitted successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Error submitting section: {ex.Message}" });
        }
    }

    [HttpPost("{id}/timeout")]
    public async Task<IActionResult> TimeoutAttempt(Guid id)
    {
        var result = await _attemptService.TimeoutAttemptAsync(id);
        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet("in-progress")]
    public async Task<IActionResult> GetInProgressAttempt([FromQuery] Guid trainingId)
    {
        var userId = GetCurrentUserId();
        var attempt = await _attemptService.GetInProgressAttemptAsync(userId, trainingId);
        if (attempt == null)
            return NotFound();

        return Ok(attempt);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyAttempts()
    {
        var userId = GetCurrentUserId();
        var attempts = await _attemptService.GetUserAttemptsAsync(userId);
        return Ok(attempts);
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}
