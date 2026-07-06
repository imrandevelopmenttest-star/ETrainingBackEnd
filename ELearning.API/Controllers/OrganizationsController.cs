using ClosedXML.Excel;
using ELearning.API.Authorization;
using ELearning.Application.DTOs.Organization;
using ELearning.Application.Services;
using ELearning.Core.Enums;
using ELearning.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationService _organizationService;
    private readonly IWebHostEnvironment _environment;
    private readonly IUnitOfWork _unitOfWork;

    public OrganizationsController(IOrganizationService organizationService, IWebHostEnvironment environment, IUnitOfWork unitOfWork)
    {
        _organizationService = organizationService;
        _environment = environment;
        _unitOfWork = unitOfWork;
    }

    [HttpGet]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> GetAll()
    {
        var organizations = await _organizationService.GetAllOrganizationsAsync();
        return Ok(organizations);
    }

    [HttpGet("{id}")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var organization = await _organizationService.GetOrganizationByIdAsync(id);
        if (organization == null)
            return NotFound();

        return Ok(organization);
    }

    [HttpPost]
    [HasPermission("organizations.create")]
    public async Task<IActionResult> Create([FromForm] string name, [FromForm] string? description, IFormFile logo)
    {
        // Logo is mandatory
        if (logo == null || logo.Length == 0)
            return BadRequest(new { message = "Logo is required" });

        // Validate file type
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".svg" };
        var extension = Path.GetExtension(logo.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
            return BadRequest(new { message = "Invalid file type. Allowed: jpg, jpeg, png, gif, svg" });

        // Save logo file
        var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "logos");
        Directory.CreateDirectory(uploadsFolder);

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await logo.CopyToAsync(stream);
        }

        var dto = new CreateOrganizationDto
        {
            Name = name,
            Description = description,
            LogoUrl = $"/uploads/logos/{uniqueFileName}"
        };

        var organization = await _organizationService.CreateOrganizationAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = organization.Id }, organization);
    }

    [HttpPut("{id}")]
    [HasPermission("organizations.edit")]
    public async Task<IActionResult> Update(Guid id, [FromForm] string? name, [FromForm] string? description, [FromForm] bool? isActive, IFormFile? logo)
    {
        var dto = new UpdateOrganizationDto
        {
            Name = name,
            Description = description,
            IsActive = isActive
        };

        // If logo is provided, upload it
        if (logo != null && logo.Length > 0)
        {
            // Validate file type
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".svg" };
            var extension = Path.GetExtension(logo.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                return BadRequest(new { message = "Invalid file type. Allowed: jpg, jpeg, png, gif, svg" });

            // Save logo file
            var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "logos");
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await logo.CopyToAsync(stream);
            }

            dto.LogoUrl = $"/uploads/logos/{uniqueFileName}";
        }

        var organization = await _organizationService.UpdateOrganizationAsync(id, dto);
        if (organization == null)
            return NotFound();

        return Ok(organization);
    }

    [HttpDelete("{id}")]
    [HasPermission("organizations.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            var result = await _organizationService.DeleteOrganizationAsync(id);
            if (!result)
                return NotFound();

            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("{id}/users")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> GetOrganizationUsers(Guid id)
    {
        var users = await _unitOfWork.Users.Query()
            .Where(u => u.OrganizationId == id)
            .Include(u => u.Role)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.FirstName,
                u.LastName,
                FullName = u.FirstName + " " + u.LastName,
                Role = u.Role != null ? u.Role.Name : "Unknown",
                u.IsActive,
                u.CreatedAt
            })
            .OrderBy(u => u.FirstName)
            .ToListAsync();

        return Ok(users);
    }

    [HttpGet("{id}/folders")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> GetOrganizationFolders(Guid id)
    {
        var folders = await _unitOfWork.Folders.Query()
            .Where(f => f.OrganizationId == id)
            .Include(f => f.FolderTrainings)
            .Select(f => new
            {
                f.Id,
                f.Title,
                f.Description,
                f.Status,
                f.IsActive,
                f.CreatedAt,
                TrainingCount = f.FolderTrainings.Count
            })
            .OrderBy(f => f.Title)
            .ToListAsync();

        return Ok(folders);
    }

    [HttpGet("{id}/trainings")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> GetOrganizationTrainings(Guid id)
    {
        var trainings = await _unitOfWork.Trainings.Query()
            .Where(t => t.OrganizationId == id)
            .Include(t => t.Sections)
            .Select(t => new
            {
                t.Id,
                t.Title,
                t.Code,
                t.Description,
                t.IsActive,
                t.CreatedAt,
                SectionCount = t.Sections.Count
            })
            .OrderBy(t => t.Title)
            .ToListAsync();

        return Ok(trainings);
    }

    [HttpGet("{id}/statistics")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> GetOrganizationStatistics(Guid id)
    {
        // Get all users in the organization
        var users = await _unitOfWork.Users.Query()
            .Where(u => u.OrganizationId == id)
            .ToListAsync();

        var userIds = users.Select(u => u.Id).ToList();

        // Get all user trainings for users in this organization
        var userTrainings = await _unitOfWork.UserTrainings.Query()
            .Where(ut => userIds.Contains(ut.UserId))
            .Include(ut => ut.TrainingAttempts)
                .ThenInclude(ta => ta.TrainingResult)
            .ToListAsync();

        // Calculate statistics
        var totalAssigned = userTrainings.Count;
        var notStarted = userTrainings.Count(ut => ut.Status == AssignmentStatus.NotStarted);
        var inProgress = userTrainings.Count(ut => ut.Status == AssignmentStatus.InProgress);
        var completed = userTrainings.Count(ut => ut.Status == AssignmentStatus.Completed);

        // For passed/failed, we need to check the training results
        var passed = userTrainings.Count(ut =>
            ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed));
        var failed = userTrainings.Count(ut =>
            ut.Status == AssignmentStatus.Completed &&
            ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && !ta.TrainingResult.IsPassed) &&
            !ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed));

        // User statistics
        var userStats = new List<object>();
        foreach (var user in users)
        {
            var userAssignments = userTrainings.Where(ut => ut.UserId == user.Id).ToList();
            userStats.Add(new
            {
                UserId = user.Id,
                UserName = $"{user.FirstName} {user.LastName}",
                Email = user.Email,
                TotalAssigned = userAssignments.Count,
                NotStarted = userAssignments.Count(ut => ut.Status == AssignmentStatus.NotStarted),
                InProgress = userAssignments.Count(ut => ut.Status == AssignmentStatus.InProgress),
                Completed = userAssignments.Count(ut => ut.Status == AssignmentStatus.Completed),
                Passed = userAssignments.Count(ut =>
                    ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed)),
                Failed = userAssignments.Count(ut =>
                    ut.Status == AssignmentStatus.Completed &&
                    ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && !ta.TrainingResult.IsPassed) &&
                    !ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed))
            });
        }

        // Folder and training counts
        var folderCount = await _unitOfWork.Folders.CountAsync(f => f.OrganizationId == id);
        var trainingCount = await _unitOfWork.Trainings.CountAsync(t => t.OrganizationId == id);

        // Calculate rates
        var completionRate = totalAssigned > 0 ? Math.Round((double)completed / totalAssigned * 100, 1) : 0;
        var passRate = completed > 0 ? Math.Round((double)passed / completed * 100, 1) : 0;

        return Ok(new
        {
            Summary = new
            {
                TotalUsers = users.Count,
                ActiveUsers = users.Count(u => u.IsActive),
                InactiveUsers = users.Count(u => !u.IsActive),
                TotalFolders = folderCount,
                TotalTrainings = trainingCount,
                TotalAssignments = totalAssigned,
                NotStarted = notStarted,
                InProgress = inProgress,
                Completed = completed,
                Passed = passed,
                Failed = failed,
                CompletionRate = completionRate,
                PassRate = passRate
            },
            UserStats = userStats
        });
    }

    [HttpGet("{id}/export/users")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> ExportUsers(Guid id)
    {
        var organization = await _organizationService.GetOrganizationByIdAsync(id);
        if (organization == null) return NotFound();

        var users = await _unitOfWork.Users.Query()
            .Where(u => u.OrganizationId == id)
            .Include(u => u.Role)
            .OrderBy(u => u.FirstName)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Users");

        // Headers
        worksheet.Cell(1, 1).Value = "First Name";
        worksheet.Cell(1, 2).Value = "Last Name";
        worksheet.Cell(1, 3).Value = "Email";
        worksheet.Cell(1, 4).Value = "Role";
        worksheet.Cell(1, 5).Value = "Status";
        worksheet.Cell(1, 6).Value = "Created Date";

        // Style headers
        var headerRange = worksheet.Range(1, 1, 1, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#667eea");
        headerRange.Style.Font.FontColor = XLColor.White;

        // Data
        for (int i = 0; i < users.Count; i++)
        {
            var user = users[i];
            worksheet.Cell(i + 2, 1).Value = user.FirstName;
            worksheet.Cell(i + 2, 2).Value = user.LastName;
            worksheet.Cell(i + 2, 3).Value = user.Email;
            worksheet.Cell(i + 2, 4).Value = user.Role?.Name ?? "Unknown";
            worksheet.Cell(i + 2, 5).Value = user.IsActive ? "Active" : "Inactive";
            worksheet.Cell(i + 2, 6).Value = user.CreatedAt.ToString("yyyy-MM-dd");
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{organization.Name}_Users_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpGet("{id}/export/folders")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> ExportFolders(Guid id)
    {
        var organization = await _organizationService.GetOrganizationByIdAsync(id);
        if (organization == null) return NotFound();

        var folders = await _unitOfWork.Folders.Query()
            .Where(f => f.OrganizationId == id)
            .Include(f => f.FolderTrainings)
            .OrderBy(f => f.Title)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Folders");

        // Headers
        worksheet.Cell(1, 1).Value = "Title";
        worksheet.Cell(1, 2).Value = "Description";
        worksheet.Cell(1, 3).Value = "Status";
        worksheet.Cell(1, 4).Value = "Is Active";
        worksheet.Cell(1, 5).Value = "Training Count";
        worksheet.Cell(1, 6).Value = "Created Date";

        // Style headers
        var headerRange = worksheet.Range(1, 1, 1, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#667eea");
        headerRange.Style.Font.FontColor = XLColor.White;

        // Data
        for (int i = 0; i < folders.Count; i++)
        {
            var folder = folders[i];
            worksheet.Cell(i + 2, 1).Value = folder.Title;
            worksheet.Cell(i + 2, 2).Value = folder.Description ?? "";
            worksheet.Cell(i + 2, 3).Value = folder.Status;
            worksheet.Cell(i + 2, 4).Value = folder.IsActive ? "Active" : "Inactive";
            worksheet.Cell(i + 2, 5).Value = folder.FolderTrainings.Count;
            worksheet.Cell(i + 2, 6).Value = folder.CreatedAt.ToString("yyyy-MM-dd");
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{organization.Name}_Folders_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpGet("{id}/export/trainings")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> ExportTrainings(Guid id)
    {
        var organization = await _organizationService.GetOrganizationByIdAsync(id);
        if (organization == null) return NotFound();

        var trainings = await _unitOfWork.Trainings.Query()
            .Where(t => t.OrganizationId == id)
            .Include(t => t.Sections)
            .OrderBy(t => t.Title)
            .ToListAsync();

        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Trainings");

        // Headers
        worksheet.Cell(1, 1).Value = "Code";
        worksheet.Cell(1, 2).Value = "Title";
        worksheet.Cell(1, 3).Value = "Description";
        worksheet.Cell(1, 4).Value = "Status";
        worksheet.Cell(1, 5).Value = "Section Count";
        worksheet.Cell(1, 6).Value = "Created Date";

        // Style headers
        var headerRange = worksheet.Range(1, 1, 1, 6);
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#667eea");
        headerRange.Style.Font.FontColor = XLColor.White;

        // Data
        for (int i = 0; i < trainings.Count; i++)
        {
            var training = trainings[i];
            worksheet.Cell(i + 2, 1).Value = training.Code;
            worksheet.Cell(i + 2, 2).Value = training.Title;
            worksheet.Cell(i + 2, 3).Value = training.Description ?? "";
            worksheet.Cell(i + 2, 4).Value = training.IsActive ? "Active" : "Inactive";
            worksheet.Cell(i + 2, 5).Value = training.Sections.Count;
            worksheet.Cell(i + 2, 6).Value = training.CreatedAt.ToString("yyyy-MM-dd");
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{organization.Name}_Trainings_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    [HttpGet("{id}/export/statistics")]
    [HasPermission("organizations.view")]
    public async Task<IActionResult> ExportStatistics(Guid id)
    {
        var organization = await _organizationService.GetOrganizationByIdAsync(id);
        if (organization == null) return NotFound();

        var users = await _unitOfWork.Users.Query()
            .Where(u => u.OrganizationId == id)
            .ToListAsync();

        var userIds = users.Select(u => u.Id).ToList();

        var userTrainings = await _unitOfWork.UserTrainings.Query()
            .Where(ut => userIds.Contains(ut.UserId))
            .Include(ut => ut.Training)
            .Include(ut => ut.TrainingAttempts)
                .ThenInclude(ta => ta.TrainingResult)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        // Summary Sheet
        var summarySheet = workbook.Worksheets.Add("Summary");
        summarySheet.Cell(1, 1).Value = "Organization Statistics";
        summarySheet.Cell(1, 1).Style.Font.Bold = true;
        summarySheet.Cell(1, 1).Style.Font.FontSize = 16;

        summarySheet.Cell(3, 1).Value = "Metric";
        summarySheet.Cell(3, 2).Value = "Value";
        summarySheet.Range(3, 1, 3, 2).Style.Font.Bold = true;
        summarySheet.Range(3, 1, 3, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#667eea");
        summarySheet.Range(3, 1, 3, 2).Style.Font.FontColor = XLColor.White;

        var totalAssigned = userTrainings.Count;
        var notStarted = userTrainings.Count(ut => ut.Status == AssignmentStatus.NotStarted);
        var inProgress = userTrainings.Count(ut => ut.Status == AssignmentStatus.InProgress);
        var completed = userTrainings.Count(ut => ut.Status == AssignmentStatus.Completed);
        var passed = userTrainings.Count(ut => ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed));
        var failed = completed - passed;

        summarySheet.Cell(4, 1).Value = "Total Users";
        summarySheet.Cell(4, 2).Value = users.Count;
        summarySheet.Cell(5, 1).Value = "Active Users";
        summarySheet.Cell(5, 2).Value = users.Count(u => u.IsActive);
        summarySheet.Cell(6, 1).Value = "Total Assignments";
        summarySheet.Cell(6, 2).Value = totalAssigned;
        summarySheet.Cell(7, 1).Value = "Not Started";
        summarySheet.Cell(7, 2).Value = notStarted;
        summarySheet.Cell(8, 1).Value = "In Progress";
        summarySheet.Cell(8, 2).Value = inProgress;
        summarySheet.Cell(9, 1).Value = "Completed";
        summarySheet.Cell(9, 2).Value = completed;
        summarySheet.Cell(10, 1).Value = "Passed";
        summarySheet.Cell(10, 2).Value = passed;
        summarySheet.Cell(11, 1).Value = "Failed";
        summarySheet.Cell(11, 2).Value = failed;

        summarySheet.Columns().AdjustToContents();

        // User Statistics Sheet
        var userSheet = workbook.Worksheets.Add("User Statistics");
        userSheet.Cell(1, 1).Value = "User Name";
        userSheet.Cell(1, 2).Value = "Email";
        userSheet.Cell(1, 3).Value = "Total Assigned";
        userSheet.Cell(1, 4).Value = "Not Started";
        userSheet.Cell(1, 5).Value = "In Progress";
        userSheet.Cell(1, 6).Value = "Completed";
        userSheet.Cell(1, 7).Value = "Passed";
        userSheet.Cell(1, 8).Value = "Failed";

        var userHeaderRange = userSheet.Range(1, 1, 1, 8);
        userHeaderRange.Style.Font.Bold = true;
        userHeaderRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#667eea");
        userHeaderRange.Style.Font.FontColor = XLColor.White;

        int row = 2;
        foreach (var user in users)
        {
            var userAssignments = userTrainings.Where(ut => ut.UserId == user.Id).ToList();
            var userPassed = userAssignments.Count(ut => ut.TrainingAttempts.Any(ta => ta.TrainingResult != null && ta.TrainingResult.IsPassed));
            var userCompleted = userAssignments.Count(ut => ut.Status == AssignmentStatus.Completed);

            userSheet.Cell(row, 1).Value = $"{user.FirstName} {user.LastName}";
            userSheet.Cell(row, 2).Value = user.Email;
            userSheet.Cell(row, 3).Value = userAssignments.Count;
            userSheet.Cell(row, 4).Value = userAssignments.Count(ut => ut.Status == AssignmentStatus.NotStarted);
            userSheet.Cell(row, 5).Value = userAssignments.Count(ut => ut.Status == AssignmentStatus.InProgress);
            userSheet.Cell(row, 6).Value = userCompleted;
            userSheet.Cell(row, 7).Value = userPassed;
            userSheet.Cell(row, 8).Value = userCompleted - userPassed;
            row++;
        }

        userSheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        return File(stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{organization.Name}_Statistics_{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
