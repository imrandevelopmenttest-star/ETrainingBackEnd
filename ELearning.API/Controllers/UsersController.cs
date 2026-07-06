using ELearning.API.Authorization;
using ELearning.Application.DTOs.User;
using ELearning.Application.Services;
using ELearning.Core.Entities;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ClosedXML.Excel;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _context;
    private readonly IEmailSenderService _emailSenderService;
    private readonly IConfiguration _configuration;

    public UsersController(IUnitOfWork unitOfWork, AppDbContext context, IEmailSenderService emailSenderService, IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _context = context;
        _emailSenderService = emailSenderService;
        _configuration = configuration;
    }

    [HttpGet]
    [HasPermission("users.view")]
    public async Task<IActionResult> GetAll([FromQuery] Guid? organizationId = null)
    {
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        Guid? currentUserOrgId = currentUserOrgClaim != null ? Guid.Parse(currentUserOrgClaim) : null;

        var query = _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .AsQueryable();

        // If Admin (not SuperAdmin), filter by their organization
        if (currentUserRole != "SuperAdmin")
        {
            if (currentUserOrgId.HasValue)
            {
                query = query.Where(u => u.OrganizationId == currentUserOrgId.Value);
            }
        }
        else if (organizationId.HasValue)
        {
            // SuperAdmin can optionally filter by organization
            query = query.Where(u => u.OrganizationId == organizationId.Value);
        }

        var users = await query.ToListAsync();
        var result = users.Select(u => new UserResponseDto
        {
            Id = u.Id,
            Email = u.Email,
            FirstName = u.FirstName,
            LastName = u.LastName,
            FullName = u.FullName,
            Role = u.Role.Name,
            RoleId = u.RoleId,
            IsActive = u.IsActive,
            CreatedAt = u.CreatedAt,
            UpdatedAt = u.UpdatedAt,
            OrganizationId = u.OrganizationId,
            OrganizationName = u.Organization?.Name,
            CreatedById = u.CreatedById,
            CreatedByName = u.CreatedByName,
            UpdatedById = u.UpdatedById,
            UpdatedByName = u.UpdatedByName
        });

        return Ok(result);
    }

    [HttpGet("{id}")]
    [HasPermission("users.view")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var user = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            var currentUserOrgId = Guid.Parse(currentUserOrgClaim);
            if (user.OrganizationId != currentUserOrgId)
                return Forbid();
        }

        return Ok(new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Role = user.Role.Name,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            OrganizationId = user.OrganizationId,
            OrganizationName = user.Organization?.Name,
            CreatedById = user.CreatedById,
            CreatedByName = user.CreatedByName,
            UpdatedById = user.UpdatedById,
            UpdatedByName = user.UpdatedByName
        });
    }

    [HttpPost]
    [HasPermission("users.create")]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        // Validate email format
        if (string.IsNullOrWhiteSpace(dto.Email) || !IsValidEmail(dto.Email))
            return BadRequest(new { message = "A valid email address is required" });

        var existingUser = await _unitOfWork.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (existingUser != null)
            return BadRequest(new { message = "Email already exists" });

        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        Guid? organizationId = dto.OrganizationId;

        // If Admin (not SuperAdmin), use their organization
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            organizationId = Guid.Parse(currentUserOrgClaim);
        }

        // Get the role by ID or name
        Role? role = null;
        if (dto.RoleId.HasValue)
        {
            role = await _context.Roles.FindAsync(dto.RoleId.Value);
        }
        else if (!string.IsNullOrEmpty(dto.Role))
        {
            role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == dto.Role);
        }

        if (role == null)
            return BadRequest(new { message = "Invalid role" });

        // Generate temporary password
        var temporaryPassword = GenerateTemporaryPassword();

        // Get current user info for audit
        var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var currentUserName = User.FindFirst(ClaimTypes.Name)?.Value ?? User.FindFirst(ClaimTypes.Email)?.Value;

        var user = new User
        {
            Email = dto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword),
            FirstName = dto.FirstName,
            LastName = dto.LastName,
            RoleId = role.Id,
            IsActive = true,
            MustChangePassword = true,
            OrganizationId = organizationId,
            CreatedById = currentUserId != null ? Guid.Parse(currentUserId) : null,
            CreatedByName = currentUserName
        };

        await _unitOfWork.Users.AddAsync(user);
        await _unitOfWork.SaveChangesAsync();

        // Reload to get organization name and role
        var createdUser = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == user.Id);

        // Send welcome email with temporary password
        try
        {
            var organizationName = createdUser?.Organization?.Name ?? "E-Learning Platform";
            var loginUrl = _configuration["App:LoginUrl"] ?? "http://localhost:4200/login";

            await _emailSenderService.SendWelcomeEmailAsync(
                user.Email,
                user.FullName,
                temporaryPassword,
                organizationName,
                loginUrl,
                organizationId
            );
        }
        catch (Exception ex)
        {
            // Log the error but don't fail the user creation
            Console.WriteLine($"Failed to send welcome email: {ex.Message}");
        }

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Role = createdUser!.Role.Name,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            OrganizationId = createdUser?.OrganizationId,
            OrganizationName = createdUser?.Organization?.Name,
            CreatedById = user.CreatedById,
            CreatedByName = user.CreatedByName,
            UpdatedById = user.UpdatedById,
            UpdatedByName = user.UpdatedByName
        });
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private static string GenerateTemporaryPassword(int length = 12)
    {
        const string upperCase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lowerCase = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string special = "!@#$%^&*";
        const string allChars = upperCase + lowerCase + digits + special;

        var random = new Random();
        var password = new char[length];

        // Ensure at least one of each type
        password[0] = upperCase[random.Next(upperCase.Length)];
        password[1] = lowerCase[random.Next(lowerCase.Length)];
        password[2] = digits[random.Next(digits.Length)];
        password[3] = special[random.Next(special.Length)];

        // Fill the rest randomly
        for (int i = 4; i < length; i++)
        {
            password[i] = allChars[random.Next(allChars.Length)];
        }

        // Shuffle the password
        return new string(password.OrderBy(_ => random.Next()).ToArray());
    }

    [HttpPut("{id}")]
    [HasPermission("users.edit")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserDto dto)
    {
        var user = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id);
        if (user == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            var currentUserOrgId = Guid.Parse(currentUserOrgClaim);
            if (user.OrganizationId != currentUserOrgId)
                return Forbid();
        }

        if (dto.FirstName != null) user.FirstName = dto.FirstName;
        if (dto.LastName != null) user.LastName = dto.LastName;
        if (dto.IsActive.HasValue) user.IsActive = dto.IsActive.Value;

        // Handle role update by ID or name
        if (dto.RoleId.HasValue)
        {
            var role = await _context.Roles.FindAsync(dto.RoleId.Value);
            if (role != null)
                user.RoleId = role.Id;
        }
        else if (!string.IsNullOrEmpty(dto.Role))
        {
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == dto.Role);
            if (role != null)
                user.RoleId = role.Id;
        }

        // Set audit fields
        var currentUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var currentUserName = User.FindFirst(ClaimTypes.Name)?.Value ?? User.FindFirst(ClaimTypes.Email)?.Value;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedById = currentUserId != null ? Guid.Parse(currentUserId) : null;
        user.UpdatedByName = currentUserName;

        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        // Reload to get updated role
        user = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == id);

        return Ok(new UserResponseDto
        {
            Id = user!.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Role = user.Role.Name,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            OrganizationId = user.OrganizationId,
            OrganizationName = user.Organization?.Name,
            CreatedById = user.CreatedById,
            CreatedByName = user.CreatedByName,
            UpdatedById = user.UpdatedById,
            UpdatedByName = user.UpdatedByName
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyProfile()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return NotFound();

        return Ok(new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Role = user.Role.Name,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            OrganizationId = user.OrganizationId,
            OrganizationName = user.Organization?.Name
        });
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateProfileDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Organization)
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.FirstName))
            user.FirstName = dto.FirstName;
        if (!string.IsNullOrWhiteSpace(dto.LastName))
            user.LastName = dto.LastName;

        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        return Ok(new UserResponseDto
        {
            Id = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            FullName = user.FullName,
            Role = user.Role.Name,
            RoleId = user.RoleId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            OrganizationId = user.OrganizationId,
            OrganizationName = user.Organization?.Name
        });
    }

    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Organization)
            .FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
            return NotFound();

        // Verify current password
        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "Current password is incorrect" });

        // Validate new password
        if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 8)
            return BadRequest(new { message = "New password must be at least 8 characters" });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
        user.MustChangePassword = false;
        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        // Send password changed notification email
        try
        {
            var organizationName = user.Organization?.Name ?? "E-Learning Platform";
            var loginUrl = _configuration["App:LoginUrl"] ?? "http://localhost:4200/login";

            await _emailSenderService.SendPasswordChangedEmailAsync(
                user.Email,
                user.FullName,
                organizationName,
                loginUrl,
                user.OrganizationId
            );
        }
        catch (Exception ex)
        {
            // Log the error but don't fail the password change
            Console.WriteLine($"Failed to send password changed email: {ex.Message}");
        }

        return Ok(new { message = "Password changed successfully" });
    }

    [HttpPost("import")]
    [HasPermission("users.create")]
    public async Task<IActionResult> ImportUsers([FromForm] IFormFile file, [FromForm] Guid organizationId)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Please upload a file" });

        var allowedExtensions = new[] { ".xlsx", ".xls", ".csv" };
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(extension))
            return BadRequest(new { message = "Please upload an Excel (.xlsx, .xls) or CSV file" });

        // Verify organization access
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;

        if (currentUserRole != "SuperAdmin")
        {
            // Non-SuperAdmin can only import to their own organization
            if (currentUserOrgClaim != null)
            {
                var currentUserOrgId = Guid.Parse(currentUserOrgClaim);
                if (organizationId != currentUserOrgId)
                    return Forbid();
            }
        }

        // Verify organization exists
        var organization = await _context.Organizations.FindAsync(organizationId);
        if (organization == null)
            return BadRequest(new { message = "Organization not found" });

        // Get current user info for audit
        var importUserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var importUserName = User.FindFirst(ClaimTypes.Name)?.Value ?? User.FindFirst(ClaimTypes.Email)?.Value;
        Guid? importerGuid = importUserId != null ? Guid.Parse(importUserId) : null;

        var successfulUsers = new List<ImportedUserDto>();
        var failedUsers = new List<FailedImportUserDto>();
        var rowNumber = 1; // Start at 1 for header row

        try
        {
            using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheet(1);
            var rows = worksheet.RangeUsed().RowsUsed().Skip(1); // Skip header row

            foreach (var row in rows)
            {
                rowNumber++;
                var firstName = row.Cell(1).GetString().Trim();
                var lastName = row.Cell(2).GetString().Trim();
                var email = row.Cell(3).GetString().Trim().ToLowerInvariant();
                var roleName = row.Cell(4).GetString().Trim();

                // Validate required fields
                if (string.IsNullOrEmpty(firstName))
                {
                    failedUsers.Add(new FailedImportUserDto
                    {
                        RowNumber = rowNumber,
                        FirstName = firstName,
                        LastName = lastName,
                        Email = email,
                        Reason = "First name is required"
                    });
                    continue;
                }

                if (string.IsNullOrEmpty(lastName))
                {
                    failedUsers.Add(new FailedImportUserDto
                    {
                        RowNumber = rowNumber,
                        FirstName = firstName,
                        LastName = lastName,
                        Email = email,
                        Reason = "Last name is required"
                    });
                    continue;
                }

                if (string.IsNullOrEmpty(email) || !IsValidEmail(email))
                {
                    failedUsers.Add(new FailedImportUserDto
                    {
                        RowNumber = rowNumber,
                        FirstName = firstName,
                        LastName = lastName,
                        Email = email,
                        Reason = "Invalid email address"
                    });
                    continue;
                }

                // Check if email already exists
                var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
                if (existingUser != null)
                {
                    failedUsers.Add(new FailedImportUserDto
                    {
                        RowNumber = rowNumber,
                        FirstName = firstName,
                        LastName = lastName,
                        Email = email,
                        Reason = "Email already exists"
                    });
                    continue;
                }

                // Get role (default to Trainee)
                if (string.IsNullOrEmpty(roleName))
                    roleName = "Trainee";

                var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name.ToLower() == roleName.ToLower());
                if (role == null)
                {
                    // Default to Trainee if role not found
                    role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "Trainee");
                    if (role == null)
                    {
                        failedUsers.Add(new FailedImportUserDto
                        {
                            RowNumber = rowNumber,
                            FirstName = firstName,
                            LastName = lastName,
                            Email = email,
                            Reason = $"Role '{roleName}' not found"
                        });
                        continue;
                    }
                }

                // Generate temporary password
                var temporaryPassword = GenerateTemporaryPassword();

                // Create user
                var user = new User
                {
                    Email = email,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(temporaryPassword),
                    FirstName = firstName,
                    LastName = lastName,
                    RoleId = role.Id,
                    IsActive = true,
                    MustChangePassword = true,
                    OrganizationId = organizationId,
                    CreatedById = importerGuid,
                    CreatedByName = importUserName
                };

                await _context.Users.AddAsync(user);
                await _context.SaveChangesAsync();

                // Send welcome email
                try
                {
                    var loginUrl = _configuration["App:LoginUrl"] ?? "http://localhost:4200/login";
                    await _emailSenderService.SendWelcomeEmailAsync(
                        user.Email,
                        user.FullName,
                        temporaryPassword,
                        organization.Name,
                        loginUrl,
                        organizationId
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed to send welcome email to {email}: {ex.Message}");
                }

                successfulUsers.Add(new ImportedUserDto
                {
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    Role = role.Name
                });
            }
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Error processing file: {ex.Message}" });
        }

        return Ok(new ImportUserResultDto
        {
            SuccessfulUsers = successfulUsers,
            FailedUsers = failedUsers,
            TotalProcessed = successfulUsers.Count + failedUsers.Count,
            SuccessCount = successfulUsers.Count,
            FailureCount = failedUsers.Count
        });
    }

    [HttpDelete("{id}")]
    [HasPermission("users.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        // Check organization access for non-SuperAdmin
        var currentUserRole = User.FindFirst(ClaimTypes.Role)?.Value;
        var currentUserOrgClaim = User.FindFirst("OrganizationId")?.Value;
        if (currentUserRole != "SuperAdmin" && currentUserOrgClaim != null)
        {
            var currentUserOrgId = Guid.Parse(currentUserOrgClaim);
            if (user.OrganizationId != currentUserOrgId)
                return Forbid();
        }

        _unitOfWork.Users.Remove(user);
        await _unitOfWork.SaveChangesAsync();

        return NoContent();
    }
}
