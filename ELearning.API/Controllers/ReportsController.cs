using ELearning.Application.DTOs.Report;
using ELearning.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportsController(IReportingService reportingService)
    {
        _reportingService = reportingService;
    }

    private Guid? GetOrganizationId(Guid? requestedOrgId)
    {
        var role = User.FindFirst(ClaimTypes.Role)?.Value;
        if (role == "SuperAdmin")
        {
            // SuperAdmin can filter by any organization or see all
            return requestedOrgId;
        }

        // Non-SuperAdmin users are restricted to their own organization
        var orgClaim = User.FindFirst("OrganizationId")?.Value;
        return orgClaim != null ? Guid.Parse(orgClaim) : null;
    }

    private ReportFilterDto BuildFilter(Guid? organizationId, DateTime? fromDate, DateTime? toDate)
    {
        return new ReportFilterDto
        {
            OrganizationId = GetOrganizationId(organizationId),
            FromDate = fromDate,
            ToDate = toDate
        };
    }

    [HttpGet("organizations")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> GetOrganizations()
    {
        var organizations = await _reportingService.GetOrganizationsAsync();
        return Ok(organizations);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboardSummary(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var summary = await _reportingService.GetDashboardSummaryAsync(filter);
        return Ok(summary);
    }

    [HttpGet("compliance/data")]
    public async Task<IActionResult> GetComplianceData(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var data = await _reportingService.GetComplianceDataAsync(filter);
        return Ok(data);
    }

    [HttpGet("training-stats")]
    public async Task<IActionResult> GetTrainingStats(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var stats = await _reportingService.GetTrainingStatsAsync(filter);
        return Ok(stats);
    }

    [HttpGet("top-performers")]
    public async Task<IActionResult> GetTopPerformers(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int limit = 10)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var performers = await _reportingService.GetTopPerformersAsync(filter, limit);
        return Ok(performers);
    }

    [HttpGet("monthly-trend")]
    public async Task<IActionResult> GetMonthlyTrend(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        [FromQuery] int months = 6)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var stats = await _reportingService.GetTrainingStatsAsync(filter);
        return Ok(stats.MonthlyTrend);
    }

    // Detailed Reports

    [HttpGet("user-completions")]
    public async Task<IActionResult> GetUserCompletions(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var completions = await _reportingService.GetUserCompletionsAsync(filter);
        return Ok(completions);
    }

    [HttpGet("training-attempts")]
    public async Task<IActionResult> GetTrainingAttempts(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var attempts = await _reportingService.GetTrainingAttemptsAsync(filter);
        return Ok(attempts);
    }

    [HttpGet("registered-users")]
    public async Task<IActionResult> GetRegisteredUsers(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var users = await _reportingService.GetRegisteredUsersAsync(filter);
        return Ok(users);
    }

    [HttpGet("created-trainings")]
    public async Task<IActionResult> GetCreatedTrainings(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var trainings = await _reportingService.GetCreatedTrainingsAsync(filter);
        return Ok(trainings);
    }

    [HttpGet("created-folders")]
    public async Task<IActionResult> GetCreatedFolders(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var folders = await _reportingService.GetCreatedFoldersAsync(filter);
        return Ok(folders);
    }

    [HttpGet("assignments")]
    public async Task<IActionResult> GetAssignments(
        [FromQuery] Guid? organizationId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate)
    {
        var filter = BuildFilter(organizationId, fromDate, toDate);
        var assignments = await _reportingService.GetAssignmentsAsync(filter);
        return Ok(assignments);
    }
}
