using ELearning.Application.DTOs.Assignment;
using ELearning.Core.Entities;
using ELearning.Core.Enums;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ELearning.Application.Services;

public class AssignmentService : IAssignmentService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _context;
    private readonly IEmailSenderService _emailSenderService;
    private readonly IConfiguration _configuration;

    public AssignmentService(IUnitOfWork unitOfWork, AppDbContext context, IEmailSenderService emailSenderService, IConfiguration configuration)
    {
        _unitOfWork = unitOfWork;
        _context = context;
        _emailSenderService = emailSenderService;
        _configuration = configuration;
    }

    public async Task<UserChecklistDto?> AssignChecklistToUserAsync(AssignChecklistDto dto)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(dto.UserId);
        var checklist = await _context.Checklists
            .Include(c => c.ChecklistTrainings)
            .FirstOrDefaultAsync(c => c.Id == dto.ChecklistId);

        if (user == null || checklist == null) return null;

        // Create user checklist
        var userChecklist = new UserChecklist
        {
            UserId = dto.UserId,
            ChecklistId = dto.ChecklistId,
            DueDate = dto.DueDate,
            Status = AssignmentStatus.NotStarted
        };

        await _unitOfWork.UserChecklists.AddAsync(userChecklist);
        await _unitOfWork.SaveChangesAsync();

        // Create user trainings for each training in the checklist
        var userTrainings = checklist.ChecklistTrainings.Select(ct => new UserTraining
        {
            UserId = dto.UserId,
            TrainingId = ct.TrainingId,
            UserChecklistId = userChecklist.Id,
            DueDate = dto.DueDate,
            Status = AssignmentStatus.NotStarted
        });

        await _unitOfWork.UserTrainings.AddRangeAsync(userTrainings);
        await _unitOfWork.SaveChangesAsync();

        return new UserChecklistDto
        {
            Id = userChecklist.Id,
            UserId = user.Id,
            UserName = user.FullName,
            ChecklistId = checklist.Id,
            ChecklistTitle = checklist.Title,
            AssignedAt = userChecklist.AssignedAt,
            DueDate = userChecklist.DueDate,
            Status = userChecklist.Status.ToString(),
            TotalTrainings = checklist.ChecklistTrainings.Count,
            CompletedTrainings = 0
        };
    }

    public async Task<IEnumerable<UserChecklistDto>> GetUserChecklistsAsync(Guid userId)
    {
        return await _context.UserChecklists
            .AsNoTracking()
            .Where(uc => uc.UserId == userId)
            .Select(uc => new UserChecklistDto
            {
                Id = uc.Id,
                UserId = uc.UserId,
                UserName = uc.User.FullName,
                ChecklistId = uc.ChecklistId,
                ChecklistTitle = uc.Checklist.Title,
                AssignedAt = uc.AssignedAt,
                DueDate = uc.DueDate,
                Status = uc.Status.ToString(),
                TotalTrainings = uc.Checklist.ChecklistTrainings.Count(),
                CompletedTrainings = uc.UserTrainings.Count(ut => ut.Status == AssignmentStatus.Completed)
            })
            .OrderByDescending(uc => uc.AssignedAt)
            .ToListAsync();
    }

    public async Task<IEnumerable<UserChecklistDto>> GetChecklistAssignmentsAsync(Guid checklistId)
    {
        var userChecklists = await _context.UserChecklists
            .Include(uc => uc.User)
            .Include(uc => uc.Checklist)
                .ThenInclude(c => c.ChecklistTrainings)
            .Include(uc => uc.UserTrainings)
            .Where(uc => uc.ChecklistId == checklistId)
            .ToListAsync();

        return userChecklists.Select(uc => new UserChecklistDto
        {
            Id = uc.Id,
            UserId = uc.UserId,
            UserName = uc.User.FullName,
            ChecklistId = uc.ChecklistId,
            ChecklistTitle = uc.Checklist.Title,
            AssignedAt = uc.AssignedAt,
            DueDate = uc.DueDate,
            Status = uc.Status.ToString(),
            TotalTrainings = uc.Checklist.ChecklistTrainings.Count,
            CompletedTrainings = uc.UserTrainings.Count(ut => ut.Status == AssignmentStatus.Completed)
        });
    }

    public async Task<UserTrainingDto?> AssignTrainingToUserAsync(AssignTrainingDto dto)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(dto.UserId);
        var training = await _unitOfWork.Trainings.GetByIdAsync(dto.TrainingId);

        if (user == null || training == null) return null;

        var userTraining = new UserTraining
        {
            UserId = dto.UserId,
            TrainingId = dto.TrainingId,
            DueDate = dto.DueDate,
            Status = AssignmentStatus.NotStarted
        };

        await _unitOfWork.UserTrainings.AddAsync(userTraining);
        await _unitOfWork.SaveChangesAsync();

        return new UserTrainingDto
        {
            Id = userTraining.Id,
            UserId = user.Id,
            UserName = user.FullName,
            TrainingId = training.Id,
            TrainingTitle = training.Title,
            TimeLimitMinutes = training.TimeLimitMinutes,
            AssignedAt = userTraining.AssignedAt,
            DueDate = userTraining.DueDate,
            Status = userTraining.Status.ToString()
        };
    }

    public async Task<IEnumerable<UserTrainingDto>> GetUserTrainingsAsync(Guid userId)
    {
        var now = DateTime.UtcNow;

        var results = await _context.UserTrainings
            .AsNoTracking()
            .Where(ut => ut.UserId == userId)
            .Select(ut => new UserTrainingDto
            {
                Id = ut.Id,
                UserId = ut.UserId,
                UserName = ut.User.FullName,
                TrainingId = ut.TrainingId,
                TrainingTitle = ut.Training.Title,
                TrainingCode = ut.Training.Code,
                TimeLimitMinutes = ut.Training.TimeLimitMinutes,
                AssignedAt = ut.AssignedAt,
                DueDate = ut.DueDate,
                Status = ut.Status.ToString(),
                UserChecklistId = ut.UserChecklistId,
                UserFolderId = ut.UserFolderId,
                AssignedById = ut.AssignedById,
                AssignedByName = ut.AssignedBy != null ? ut.AssignedBy.FullName : null,
                ValidityMonths = ut.Training.Validity,
                IsMaintenanceMode = ut.Training.IsMaintenanceMode,
                CompletedAt = ut.TrainingAttempts
                    .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
                    .OrderByDescending(ta => ta.CompletedAt)
                    .Select(ta => ta.CompletedAt)
                    .FirstOrDefault()
            })
            .OrderByDescending(ut => ut.AssignedAt)
            .ToListAsync();

        // Calculate expiry status in memory
        foreach (var dto in results)
        {
            CalculateExpiryStatusForDto(dto, now);
        }

        return results;
    }

    private UserTrainingDto MapToUserTrainingDto(UserTraining ut)
    {
        var dto = new UserTrainingDto
        {
            Id = ut.Id,
            UserId = ut.UserId,
            UserName = ut.User?.FullName ?? string.Empty,
            TrainingId = ut.TrainingId,
            TrainingTitle = ut.Training?.Title ?? string.Empty,
            TimeLimitMinutes = ut.Training?.TimeLimitMinutes ?? 0,
            AssignedAt = ut.AssignedAt,
            DueDate = ut.DueDate,
            Status = ut.Status.ToString(),
            UserChecklistId = ut.UserChecklistId,
            UserFolderId = ut.UserFolderId,
            AssignedById = ut.AssignedById,
            AssignedByName = ut.AssignedBy?.FullName,
            ValidityMonths = ut.Training?.Validity ?? 0,
            IsMaintenanceMode = ut.Training?.IsMaintenanceMode ?? false
        };

        // Get the latest completed attempt with result
        var latestCompletedAttempt = ut.TrainingAttempts?
            .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
            .OrderByDescending(ta => ta.CompletedAt)
            .FirstOrDefault();

        if (latestCompletedAttempt != null)
        {
            dto.CompletedAt = latestCompletedAttempt.CompletedAt;
        }

        // Calculate expiry status
        CalculateExpiryStatus(dto, ut);

        return dto;
    }

    private void CalculateExpiryStatus(UserTrainingDto dto, UserTraining ut)
    {
        var now = DateTime.UtcNow;

        // Case 1: Due date expired (training not completed and due date has passed)
        if (ut.DueDate.HasValue && ut.DueDate.Value < now)
        {
            if (ut.Status == AssignmentStatus.NotStarted || ut.Status == AssignmentStatus.InProgress || ut.Status == AssignmentStatus.Failed)
            {
                dto.IsExpired = true;
                dto.Status = "Expired";
                dto.ExpiryDate = ut.DueDate;
                return;
            }
        }

        // Case 2 & 3: Validity-based expiry (only for completed/passed trainings with validity > 0)
        if ((ut.Status == AssignmentStatus.Passed || ut.Status == AssignmentStatus.Completed) &&
            dto.CompletedAt.HasValue &&
            dto.ValidityMonths > 0)
        {
            var expiryDate = dto.CompletedAt.Value.AddMonths(dto.ValidityMonths);
            dto.ExpiryDate = expiryDate;

            if (expiryDate < now)
            {
                // Training has expired based on validity
                dto.IsExpired = true;
                dto.Status = "Expired";
            }
            else
            {
                var daysUntilExpiry = (expiryDate - now).Days;
                if (daysUntilExpiry <= 5)
                {
                    // Training is expiring soon
                    dto.IsExpiring = true;
                    dto.DaysUntilExpiry = daysUntilExpiry;
                    dto.Status = "Expiring";
                }
            }
        }
    }

    public async Task<UserTrainingDto?> GetUserTrainingByIdAsync(Guid id)
    {
        var ut = await _context.UserTrainings
            .Include(ut => ut.User)
            .Include(ut => ut.Training)
            .Include(ut => ut.TrainingAttempts)
                .ThenInclude(ta => ta.TrainingResult)
            .FirstOrDefaultAsync(ut => ut.Id == id);

        if (ut == null) return null;

        return MapToUserTrainingDto(ut);
    }

    public async Task<IEnumerable<UserTrainingDto>> GetTrainingsByFolderAssignmentAsync(Guid userFolderId)
    {
        var now = DateTime.UtcNow;

        var results = await _context.UserTrainings
            .AsNoTracking()
            .Where(ut => ut.UserFolderId == userFolderId)
            .Select(ut => new UserTrainingDto
            {
                Id = ut.Id,
                UserId = ut.UserId,
                UserName = ut.User.FullName,
                TrainingId = ut.TrainingId,
                TrainingTitle = ut.Training.Title,
                TrainingCode = ut.Training.Code,
                TimeLimitMinutes = ut.Training.TimeLimitMinutes,
                AssignedAt = ut.AssignedAt,
                DueDate = ut.DueDate,
                Status = ut.Status.ToString(),
                UserChecklistId = ut.UserChecklistId,
                UserFolderId = ut.UserFolderId,
                AssignedById = ut.AssignedById,
                AssignedByName = ut.AssignedBy != null ? ut.AssignedBy.FullName : null,
                ValidityMonths = ut.Training.Validity,
                IsMaintenanceMode = ut.Training.IsMaintenanceMode,
                CompletedAt = ut.TrainingAttempts
                    .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
                    .OrderByDescending(ta => ta.CompletedAt)
                    .Select(ta => ta.CompletedAt)
                    .FirstOrDefault()
            })
            .OrderBy(ut => ut.TrainingTitle)
            .ToListAsync();

        // Calculate expiry status in memory
        foreach (var dto in results)
        {
            CalculateExpiryStatusForDto(dto, now);
        }

        return results;
    }

    public async Task<BulkAssignmentResultDto> BulkAssignTrainingsAsync(BulkAssignTrainingDto dto)
    {
        var result = new BulkAssignmentResultDto
        {
            TotalAssignments = dto.UserIds.Count * dto.TrainingIds.Count
        };

        // Get all users and trainings
        var users = await _context.Users
            .Where(u => dto.UserIds.Contains(u.Id))
            .ToListAsync();

        var trainings = await _context.Trainings
            .Where(t => dto.TrainingIds.Contains(t.Id))
            .ToListAsync();

        // Get existing assignments to avoid duplicates
        var existingAssignments = await _context.UserTrainings
            .Where(ut => dto.UserIds.Contains(ut.UserId) && dto.TrainingIds.Contains(ut.TrainingId))
            .Select(ut => new { ut.UserId, ut.TrainingId })
            .ToListAsync();

        var existingSet = existingAssignments
            .Select(e => $"{e.UserId}_{e.TrainingId}")
            .ToHashSet();

        var newAssignments = new List<UserTraining>();

        foreach (var userId in dto.UserIds)
        {
            var user = users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                result.Errors.Add($"User with ID {userId} not found");
                continue;
            }

            foreach (var trainingId in dto.TrainingIds)
            {
                var training = trainings.FirstOrDefault(t => t.Id == trainingId);
                if (training == null)
                {
                    result.Errors.Add($"Training with ID {trainingId} not found");
                    continue;
                }

                var key = $"{userId}_{trainingId}";
                if (existingSet.Contains(key))
                {
                    result.SkippedAssignments++;
                    continue;
                }

                newAssignments.Add(new UserTraining
                {
                    UserId = userId,
                    TrainingId = trainingId,
                    DueDate = dto.DueDate,
                    Status = AssignmentStatus.NotStarted,
                    AssignedById = dto.AssignedById
                });
            }
        }

        if (newAssignments.Any())
        {
            try
            {
                await _unitOfWork.UserTrainings.AddRangeAsync(newAssignments);
                await _unitOfWork.SaveChangesAsync();
                result.SuccessfulAssignments = newAssignments.Count;

                // Send email notifications - one email per user with all assigned trainings
                var loginUrl = _configuration["App:LoginUrl"] ?? "http://localhost:4200/login";

                // Group assignments by user for sending emails
                var assignmentsByUser = newAssignments
                    .GroupBy(a => a.UserId)
                    .ToList();

                foreach (var userGroup in assignmentsByUser)
                {
                    var user = users.First(u => u.Id == userGroup.Key);
                    var userWithOrg = await _context.Users
                        .Include(u => u.Organization)
                        .FirstOrDefaultAsync(u => u.Id == user.Id);

                    var organizationName = userWithOrg?.Organization?.Name ?? "E-Learning Platform";

                    // Get all training titles for this user
                    var trainingTitles = userGroup
                        .Select(a => trainings.First(t => t.Id == a.TrainingId).Title)
                        .ToList();

                    var dueDate = userGroup.First().DueDate;

                    try
                    {
                        await _emailSenderService.SendTrainingAssignmentEmailAsync(
                            user.Email,
                            user.FullName,
                            trainingTitles,
                            dueDate,
                            organizationName,
                            loginUrl,
                            userWithOrg?.OrganizationId
                        );
                    }
                    catch (Exception emailEx)
                    {
                        // Log but don't fail the assignment
                        Console.WriteLine($"Failed to send training assignment email to {user.Email}: {emailEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                result.Errors.Add($"Database error: {innerMessage}");
                throw;
            }
        }

        return result;
    }

    public async Task<BulkAssignmentResultDto> BulkAssignFoldersAsync(BulkAssignFolderDto dto)
    {
        var result = new BulkAssignmentResultDto();

        // Get all users
        var users = await _context.Users
            .Where(u => dto.UserIds.Contains(u.Id))
            .ToListAsync();

        // Get all folders with their trainings
        var folders = await _context.Folders
            .Include(f => f.FolderTrainings)
                .ThenInclude(ft => ft.Training)
            .Where(f => dto.FolderIds.Contains(f.Id))
            .ToListAsync();

        // Get existing folder assignments to avoid duplicates
        var existingFolderAssignments = await _context.UserFolders
            .Where(uf => dto.UserIds.Contains(uf.UserId) && dto.FolderIds.Contains(uf.FolderId))
            .Select(uf => new { uf.UserId, uf.FolderId })
            .ToListAsync();

        var existingFolderSet = existingFolderAssignments
            .Select(e => $"{e.UserId}_{e.FolderId}")
            .ToHashSet();

        result.TotalAssignments = dto.UserIds.Count * dto.FolderIds.Count;
        var newUserFolders = new List<UserFolder>();
        // Store folder info to create trainings after folders are saved
        var folderTrainingInfo = new List<(UserFolder userFolder, Guid trainingId)>();

        foreach (var userId in dto.UserIds)
        {
            var user = users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                result.Errors.Add($"User with ID {userId} not found");
                continue;
            }

            foreach (var folder in folders)
            {
                var folderKey = $"{userId}_{folder.Id}";
                if (existingFolderSet.Contains(folderKey))
                {
                    result.SkippedAssignments++;
                    continue;
                }

                // Create UserFolder assignment
                var userFolder = new UserFolder
                {
                    UserId = userId,
                    FolderId = folder.Id,
                    DueDate = dto.DueDate,
                    Status = AssignmentStatus.NotStarted,
                    AssignedById = dto.AssignedById
                };
                newUserFolders.Add(userFolder);

                // Store training info for later (after UserFolder is saved and has an ID)
                foreach (var folderTraining in folder.FolderTrainings)
                {
                    folderTrainingInfo.Add((userFolder, folderTraining.TrainingId));
                }
            }
        }

        if (newUserFolders.Any())
        {
            try
            {
                // Add UserFolders first and save to generate IDs
                _context.UserFolders.AddRange(newUserFolders);
                await _context.SaveChangesAsync();

                // Now create UserTrainings with the correct UserFolderId (now that folders have IDs)
                var newUserTrainings = folderTrainingInfo.Select(info => new UserTraining
                {
                    UserId = info.userFolder.UserId,
                    TrainingId = info.trainingId,
                    UserFolderId = info.userFolder.Id,  // Now has the correct ID after SaveChanges
                    DueDate = dto.DueDate,
                    Status = AssignmentStatus.NotStarted,
                    AssignedById = dto.AssignedById
                }).ToList();

                await _unitOfWork.UserTrainings.AddRangeAsync(newUserTrainings);
                await _unitOfWork.SaveChangesAsync();

                result.SuccessfulAssignments = newUserFolders.Count;

                // Send email notifications - one email per user with all assigned folders
                var loginUrl = _configuration["App:LoginUrl"] ?? "http://localhost:4200/login";

                // Group folder assignments by user
                var foldersByUser = newUserFolders
                    .GroupBy(uf => uf.UserId)
                    .ToList();

                foreach (var userGroup in foldersByUser)
                {
                    var user = users.First(u => u.Id == userGroup.Key);
                    var userWithOrg = await _context.Users
                        .Include(u => u.Organization)
                        .FirstOrDefaultAsync(u => u.Id == user.Id);

                    var organizationName = userWithOrg?.Organization?.Name ?? "E-Learning Platform";

                    // Get all folder titles and total training count for this user
                    var folderTitles = userGroup
                        .Select(uf => folders.First(f => f.Id == uf.FolderId).Title)
                        .ToList();

                    var totalTrainingCount = userGroup
                        .Sum(uf => folders.First(f => f.Id == uf.FolderId).FolderTrainings.Count);

                    var dueDate = userGroup.First().DueDate;

                    try
                    {
                        await _emailSenderService.SendFolderAssignmentEmailAsync(
                            user.Email,
                            user.FullName,
                            folderTitles,
                            totalTrainingCount,
                            dueDate,
                            organizationName,
                            loginUrl,
                            userWithOrg?.OrganizationId
                        );
                    }
                    catch (Exception emailEx)
                    {
                        // Log but don't fail the assignment
                        Console.WriteLine($"Failed to send folder assignment email to {user.Email}: {emailEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? ex.Message;
                result.Errors.Add($"Database error: {innerMessage}");
                throw;
            }
        }

        return result;
    }

    public async Task<IEnumerable<UserTrainingDto>> GetAllTrainingAssignmentsAsync(Guid? organizationId = null)
    {
        var now = DateTime.UtcNow;

        var query = _context.UserTrainings
            .AsNoTracking()
            .Where(ut => !organizationId.HasValue || ut.User.OrganizationId == organizationId.Value)
            .Select(ut => new UserTrainingDto
            {
                Id = ut.Id,
                UserId = ut.UserId,
                UserName = ut.User.FullName,
                TrainingId = ut.TrainingId,
                TrainingTitle = ut.Training.Title,
                TrainingCode = ut.Training.Code,
                TimeLimitMinutes = ut.Training.TimeLimitMinutes,
                AssignedAt = ut.AssignedAt,
                DueDate = ut.DueDate,
                Status = ut.Status.ToString(),
                UserChecklistId = ut.UserChecklistId,
                UserFolderId = ut.UserFolderId,
                AssignedById = ut.AssignedById,
                AssignedByName = ut.AssignedBy != null ? ut.AssignedBy.FullName : null,
                ValidityMonths = ut.Training.Validity,
                IsMaintenanceMode = ut.Training.IsMaintenanceMode,
                CompletedAt = ut.TrainingAttempts
                    .Where(ta => ta.Status == AttemptStatus.Completed && ta.TrainingResult != null)
                    .OrderByDescending(ta => ta.CompletedAt)
                    .Select(ta => ta.CompletedAt)
                    .FirstOrDefault()
            })
            .OrderByDescending(ut => ut.AssignedAt);

        var results = await query.ToListAsync();

        // Calculate expiry status in memory (fast for small datasets)
        foreach (var dto in results)
        {
            CalculateExpiryStatusForDto(dto, now);
        }

        return results;
    }

    private void CalculateExpiryStatusForDto(UserTrainingDto dto, DateTime now)
    {
        // Case 1: Due date expired (training not completed and due date has passed)
        if (dto.DueDate.HasValue && dto.DueDate.Value < now)
        {
            var status = dto.Status?.ToLower();
            if (status == "notstarted" || status == "inprogress" || status == "failed")
            {
                dto.IsExpired = true;
                dto.Status = "Expired";
                dto.ExpiryDate = dto.DueDate;
                return;
            }
        }

        // Case 2 & 3: Validity-based expiry (only for completed/passed trainings with validity > 0)
        var statusLower = dto.Status?.ToLower();
        if ((statusLower == "passed" || statusLower == "completed") &&
            dto.CompletedAt.HasValue &&
            dto.ValidityMonths > 0)
        {
            var expiryDate = dto.CompletedAt.Value.AddMonths(dto.ValidityMonths);
            dto.ExpiryDate = expiryDate;

            if (expiryDate < now)
            {
                dto.IsExpired = true;
                dto.Status = "Expired";
            }
            else
            {
                var daysUntilExpiry = (expiryDate - now).Days;
                dto.DaysUntilExpiry = daysUntilExpiry;

                if (daysUntilExpiry <= 30)
                {
                    dto.IsExpiring = true;
                }
            }
        }
    }

    public async Task<IEnumerable<UserFolderDto>> GetAllFolderAssignmentsAsync(Guid? organizationId = null)
    {
        var query = _context.UserFolders
            .Include(uf => uf.User)
            .Include(uf => uf.Folder)
                .ThenInclude(f => f.FolderTrainings)
            .Include(uf => uf.UserTrainings)
            .Include(uf => uf.AssignedBy)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            query = query.Where(uf => uf.User.OrganizationId == organizationId.Value);
        }

        var userFolders = await query
            .OrderByDescending(uf => uf.AssignedAt)
            .ToListAsync();

        return userFolders.Select(uf => new UserFolderDto
        {
            Id = uf.Id,
            UserId = uf.UserId,
            UserName = uf.User.FullName,
            FolderId = uf.FolderId,
            FolderTitle = uf.Folder.Title,
            AssignedAt = uf.AssignedAt,
            DueDate = uf.DueDate,
            Status = uf.Status.ToString(),
            TotalTrainings = uf.Folder.FolderTrainings.Count,
            CompletedTrainings = uf.UserTrainings.Count(ut => ut.Status == AssignmentStatus.Completed),
            AssignedById = uf.AssignedById,
            AssignedByName = uf.AssignedBy?.FullName
        });
    }

    public async Task<bool> UnassignTrainingAsync(Guid userTrainingId)
    {
        var userTraining = await _context.UserTrainings
            .Include(ut => ut.User)
                .ThenInclude(u => u.Organization)
            .Include(ut => ut.Training)
            .FirstOrDefaultAsync(ut => ut.Id == userTrainingId);

        if (userTraining == null)
            return false;

        // Store info for email before deletion
        var userEmail = userTraining.User?.Email;
        var userName = userTraining.User?.FullName;
        var trainingTitle = userTraining.Training?.Title;
        var organizationName = userTraining.User?.Organization?.Name ?? "E-Learning Platform";
        var organizationId = userTraining.User?.OrganizationId;

        _context.UserTrainings.Remove(userTraining);
        await _context.SaveChangesAsync();

        // Send unassignment email
        if (!string.IsNullOrEmpty(userEmail) && !string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(trainingTitle))
        {
            try
            {
                await _emailSenderService.SendTrainingUnassignmentEmailAsync(
                    userEmail,
                    userName,
                    new List<string> { trainingTitle },
                    organizationName,
                    organizationId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send training unassignment email: {ex.Message}");
            }
        }

        return true;
    }

    public async Task<bool> UnassignFolderAsync(Guid userFolderId)
    {
        var userFolder = await _context.UserFolders
            .Include(uf => uf.User)
                .ThenInclude(u => u.Organization)
            .Include(uf => uf.Folder)
            .Include(uf => uf.UserTrainings)
            .FirstOrDefaultAsync(uf => uf.Id == userFolderId);

        if (userFolder == null)
            return false;

        // Store info for email before deletion
        var userEmail = userFolder.User?.Email;
        var userName = userFolder.User?.FullName;
        var folderTitle = userFolder.Folder?.Title;
        var organizationName = userFolder.User?.Organization?.Name ?? "E-Learning Platform";
        var organizationId = userFolder.User?.OrganizationId;

        // Remove all associated user trainings first
        if (userFolder.UserTrainings.Any())
        {
            _context.UserTrainings.RemoveRange(userFolder.UserTrainings);
        }

        _context.UserFolders.Remove(userFolder);
        await _context.SaveChangesAsync();

        // Send unassignment email
        if (!string.IsNullOrEmpty(userEmail) && !string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(folderTitle))
        {
            try
            {
                await _emailSenderService.SendFolderUnassignmentEmailAsync(
                    userEmail,
                    userName,
                    new List<string> { folderTitle },
                    organizationName,
                    organizationId
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send folder unassignment email: {ex.Message}");
            }
        }

        return true;
    }

    public async Task<IEnumerable<UserFolderDto>> GetUserFoldersAsync(Guid userId)
    {
        return await _context.UserFolders
            .AsNoTracking()
            .Where(uf => uf.UserId == userId)
            .Select(uf => new UserFolderDto
            {
                Id = uf.Id,
                UserId = uf.UserId,
                UserName = uf.User.FullName,
                FolderId = uf.FolderId,
                FolderTitle = uf.Folder.Title,
                AssignedAt = uf.AssignedAt,
                DueDate = uf.DueDate,
                Status = uf.Status.ToString(),
                TotalTrainings = uf.Folder.FolderTrainings.Count(),
                CompletedTrainings = uf.UserTrainings.Count(ut => ut.Status == AssignmentStatus.Completed)
            })
            .OrderByDescending(uf => uf.AssignedAt)
            .ToListAsync();
    }
}
