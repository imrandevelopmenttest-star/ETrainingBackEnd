using ELearning.Application.DTOs.Folder;
using ELearning.Core.Entities;
using ELearning.Core.Enums;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class FolderService : IFolderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITrainingService _trainingService;
    private readonly AppDbContext _context;

    public FolderService(IUnitOfWork unitOfWork, ITrainingService trainingService, AppDbContext context)
    {
        _unitOfWork = unitOfWork;
        _trainingService = trainingService;
        _context = context;
    }

    public async Task<List<FolderDto>> GetAllFoldersAsync(Guid? organizationId = null)
    {
        var query = _unitOfWork.Folders
            .Query()
            .Include(f => f.FolderTrainings)
                .ThenInclude(ft => ft.Training)
            .Include(f => f.Organization)
            .AsQueryable();

        if (organizationId.HasValue)
        {
            query = query.Where(f => f.OrganizationId == organizationId.Value);
        }

        var folders = await query
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync();

        return folders.Select(MapToDto).ToList();
    }

    public async Task<FolderDto?> GetFolderByIdAsync(Guid id)
    {
        var folder = await _unitOfWork.Folders
            .Query()
            .Include(f => f.FolderTrainings)
                .ThenInclude(ft => ft.Training)
            .FirstOrDefaultAsync(f => f.Id == id);

        return folder != null ? MapToDto(folder) : null;
    }

    public async Task<FolderDto> CreateFolderAsync(CreateFolderDto dto, Guid? userId = null)
    {
        // Check for duplicate folder title
        var existingFolder = await _unitOfWork.Folders
            .Query()
            .FirstOrDefaultAsync(f => f.Title.ToLower() == dto.Title.ToLower());

        if (existingFolder != null)
        {
            throw new InvalidOperationException("Folder name already exists");
        }

        var folder = new Folder
        {
            Id = Guid.NewGuid(),
            Title = dto.Title,
            Description = dto.Description,
            LogoUrl = dto.LogoUrl,
            Status = "draft",
            CreatedById = userId,
            OrganizationId = dto.OrganizationId
        };

        await _unitOfWork.Folders.AddAsync(folder);
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(folder);
    }

    public async Task<FolderDto?> UpdateFolderAsync(Guid id, UpdateFolderDto dto)
    {
        var folder = await _unitOfWork.Folders
            .Query()
            .Include(f => f.FolderTrainings)
                .ThenInclude(ft => ft.Training)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (folder == null)
            return null;

        if (dto.Title != null)
            folder.Title = dto.Title;
        if (dto.Description != null)
            folder.Description = dto.Description;
        if (dto.LogoUrl != null)
            folder.LogoUrl = dto.LogoUrl;
        if (dto.Status != null)
            folder.Status = dto.Status;

        _unitOfWork.Folders.Update(folder);
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(folder);
    }

    public async Task<bool> DeleteFolderAsync(Guid id)
    {
        var folder = await _unitOfWork.Folders.GetByIdAsync(id);
        if (folder == null)
            return false;

        _unitOfWork.Folders.Remove(folder);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<FolderDto?> PublishFolderAsync(Guid id)
    {
        // Get folder with trainings
        var folder = await _unitOfWork.Folders
            .Query()
            .Include(f => f.FolderTrainings)
                .ThenInclude(ft => ft.Training)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (folder == null)
            return null;

        // Update all trainings in the folder to Published status
        foreach (var folderTraining in folder.FolderTrainings)
        {
            folderTraining.Training.Status = TrainingStatus.Published;
            _unitOfWork.Trainings.Update(folderTraining.Training);
        }

        // Update folder status
        folder.Status = "published";
        _unitOfWork.Folders.Update(folder);

        await _unitOfWork.SaveChangesAsync();

        return MapToDto(folder);
    }

    public async Task<FolderDto?> ArchiveFolderAsync(Guid id)
    {
        return await UpdateFolderAsync(id, new UpdateFolderDto { Status = "archived" });
    }

    public async Task<FolderDto?> AddTrainingToFolderAsync(Guid folderId, AddTrainingToFolderDto dto)
    {
        var folder = await _unitOfWork.Folders
            .Query()
            .Include(f => f.FolderTrainings)
            .FirstOrDefaultAsync(f => f.Id == folderId);

        if (folder == null)
            return null;

        var training = await _unitOfWork.Trainings.GetByIdAsync(dto.TrainingId);
        if (training == null)
            return null;

        var orderIndex = dto.OrderIndex ?? folder.FolderTrainings.Count;

        var folderTraining = new FolderTraining
        {
            Id = Guid.NewGuid(),
            FolderId = folderId,
            TrainingId = dto.TrainingId,
            OrderIndex = orderIndex
        };

        await _unitOfWork.FolderTrainings.AddAsync(folderTraining);
        await _unitOfWork.SaveChangesAsync();

        return await GetFolderByIdAsync(folderId);
    }

    public async Task<bool> RemoveTrainingFromFolderAsync(Guid folderId, Guid trainingId)
    {
        var folderTraining = await _unitOfWork.FolderTrainings
            .Query()
            .FirstOrDefaultAsync(ft => ft.FolderId == folderId && ft.TrainingId == trainingId);

        if (folderTraining == null)
            return false;

        _unitOfWork.FolderTrainings.Remove(folderTraining);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<FolderDto?> ReorderTrainingsAsync(Guid folderId, List<Guid> trainingIds)
    {
        var folder = await _unitOfWork.Folders
            .Query()
            .Include(f => f.FolderTrainings)
            .FirstOrDefaultAsync(f => f.Id == folderId);

        if (folder == null)
            return null;

        for (int i = 0; i < trainingIds.Count; i++)
        {
            var folderTraining = folder.FolderTrainings.FirstOrDefault(ft => ft.TrainingId == trainingIds[i]);
            if (folderTraining != null)
            {
                folderTraining.OrderIndex = i;
                _unitOfWork.FolderTrainings.Update(folderTraining);
            }
        }

        await _unitOfWork.SaveChangesAsync();
        return await GetFolderByIdAsync(folderId);
    }

    public async Task<FolderDto> CloneFolderAsync(Guid folderId, string? newTitle = null, Guid? userId = null, string? userName = null, Dictionary<Guid, (string? Code, string Title)>? trainingData = null)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            // Load source folder with trainings
            var sourceFolder = await _unitOfWork.Folders
                .Query()
                .Include(f => f.FolderTrainings.OrderBy(ft => ft.OrderIndex))
                    .ThenInclude(ft => ft.Training)
                .FirstOrDefaultAsync(f => f.Id == folderId);

            if (sourceFolder == null)
                throw new ArgumentException("Folder not found");

            // Validate folder title - check if it already exists for the same organization
            var clonedTitle = newTitle ?? sourceFolder.Title;
            await ValidateFolderTitleAsync(clonedTitle, sourceFolder.OrganizationId);

            // Batch validate all training codes upfront (titles can be duplicates)
            if (sourceFolder.FolderTrainings.Any())
            {
                var codesToCheck = new List<string>();

                foreach (var ft in sourceFolder.FolderTrainings)
                {
                    var code = trainingData != null && trainingData.TryGetValue(ft.TrainingId, out var data) && !string.IsNullOrWhiteSpace(data.Code)
                        ? data.Code
                        : ft.Training?.Code ?? "";

                    if (!string.IsNullOrWhiteSpace(code))
                    {
                        codesToCheck.Add(code);
                    }
                }

                if (codesToCheck.Any())
                {
                    // Check all codes in one query
                    var existingCodes = await _context.Set<Training>()
                        .Where(t => codesToCheck.Contains(t.Code) && t.OrganizationId == sourceFolder.OrganizationId)
                        .Select(t => t.Code)
                        .ToListAsync();

                    // Collect duplicate codes
                    var duplicateCodes = codesToCheck
                        .Where(code => existingCodes.Contains(code))
                        .Distinct()
                        .ToList();

                    // Build error message if duplicates exist
                    if (duplicateCodes.Any())
                    {
                        var codeList = string.Join(", ", duplicateCodes.Select(c => $"'{c}'"));
                        var errorMessage = $"Training code(s) already exist: {codeList}. Please use different values to proceed.";
                        throw new InvalidOperationException(errorMessage);
                    }
                }
            }

            // Create cloned folder (always starts as draft)
            var clonedFolder = new Folder
            {
                Id = Guid.NewGuid(),
                Title = clonedTitle,
                Description = sourceFolder.Description,
                LogoUrl = sourceFolder.LogoUrl,
                Status = "draft",
                CreatedById = userId,
                OrganizationId = sourceFolder.OrganizationId
            };

            await _unitOfWork.Folders.AddAsync(clonedFolder);

            // Clone each training in the folder (skip validation since we did it above)
            var folderTrainings = new List<FolderTraining>();
            foreach (var folderTraining in sourceFolder.FolderTrainings.OrderBy(ft => ft.OrderIndex))
            {
                // Get custom code and title if provided
                string? customTrainingCode = null;
                string? customTrainingTitle = null;
                if (trainingData != null && trainingData.TryGetValue(folderTraining.TrainingId, out var data))
                {
                    customTrainingCode = data.Code;
                    customTrainingTitle = data.Title;
                }

                // Clone the training with custom code and title (no nested transaction, skip validation)
                var clonedTraining = await _trainingService.CloneTrainingAsync(folderTraining.TrainingId, customTrainingTitle, newCode: customTrainingCode, useTransaction: false, skipValidation: true, createdById: userId, createdByName: userName);

                // Create FolderTraining entry
                folderTrainings.Add(new FolderTraining
                {
                    Id = Guid.NewGuid(),
                    FolderId = clonedFolder.Id,
                    TrainingId = clonedTraining.Id,
                    OrderIndex = folderTraining.OrderIndex
                });
            }

            // Batch add all folder trainings
            foreach (var ft in folderTrainings)
            {
                await _unitOfWork.FolderTrainings.AddAsync(ft);
            }

            await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            return MapToDto(clonedFolder);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task ValidateFolderTitleAsync(string title, Guid? organizationId)
    {
        // Check if folder title already exists for the same organization
        var existingFolder = await _unitOfWork.Folders
            .Query()
            .Where(f => f.Title == title && f.OrganizationId == organizationId)
            .FirstOrDefaultAsync();

        if (existingFolder != null)
        {
            throw new InvalidOperationException($"Folder '{title}' already exists for this organization");
        }
    }

    private static FolderDto MapToDto(Folder folder)
    {
        return new FolderDto
        {
            Id = folder.Id,
            Title = folder.Title,
            Description = folder.Description,
            LogoUrl = folder.LogoUrl,
            Status = folder.Status,
            CreatedAt = folder.CreatedAt,
            UpdatedAt = folder.UpdatedAt,
            CreatedById = folder.CreatedById,
            OrganizationId = folder.OrganizationId,
            OrganizationName = folder.Organization?.Name,
            Trainings = folder.FolderTrainings
                .OrderBy(ft => ft.OrderIndex)
                .Select(ft => new FolderTrainingDto
                {
                    TrainingId = ft.TrainingId,
                    TrainingCode = ft.Training?.Code ?? string.Empty,
                    TrainingTitle = ft.Training?.Title ?? string.Empty,
                    TrainingStatus = ft.Training?.Status.ToString() ?? string.Empty,
                    OrderIndex = ft.OrderIndex
                })
                .ToList()
        };
    }
}
