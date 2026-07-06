using ELearning.Application.DTOs.Checklist;
using ELearning.Application.DTOs.Training;
using ELearning.Core.Entities;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class ChecklistService : IChecklistService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _context;

    public ChecklistService(IUnitOfWork unitOfWork, AppDbContext context)
    {
        _unitOfWork = unitOfWork;
        _context = context;
    }

    public async Task<IEnumerable<ChecklistDto>> GetAllChecklistsAsync()
    {
        var checklists = await _context.Checklists
            .Include(c => c.ChecklistTrainings)
            .ToListAsync();

        return checklists.Select(c => new ChecklistDto
        {
            Id = c.Id,
            Title = c.Title,
            Description = c.Description,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            TrainingCount = c.ChecklistTrainings.Count
        });
    }

    public async Task<ChecklistDetailDto?> GetChecklistByIdAsync(Guid id)
    {
        var checklist = await _context.Checklists
            .Include(c => c.ChecklistTrainings.OrderBy(ct => ct.OrderIndex))
                .ThenInclude(ct => ct.Training)
                    .ThenInclude(t => t.Sections)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (checklist == null) return null;

        return new ChecklistDetailDto
        {
            Id = checklist.Id,
            Title = checklist.Title,
            Description = checklist.Description,
            IsActive = checklist.IsActive,
            CreatedAt = checklist.CreatedAt,
            TrainingCount = checklist.ChecklistTrainings.Count,
            Trainings = checklist.ChecklistTrainings.Select(ct => new TrainingDto
            {
                Id = ct.Training.Id,
                Title = ct.Training.Title,
                Description = ct.Training.Description,
                TimeLimitMinutes = ct.Training.TimeLimitMinutes,
                PassingScore = ct.Training.PassingScore,
                IsActive = ct.Training.IsActive,
                CreatedAt = ct.Training.CreatedAt,
                SectionCount = ct.Training.Sections.Count
            }).ToList()
        };
    }

    public async Task<ChecklistDto> CreateChecklistAsync(CreateChecklistDto dto)
    {
        var checklist = new Checklist
        {
            Title = dto.Title,
            Description = dto.Description,
            IsActive = true
        };

        await _unitOfWork.Checklists.AddAsync(checklist);
        await _unitOfWork.SaveChangesAsync();

        // Add trainings if provided
        if (dto.TrainingIds.Any())
        {
            var checklistTrainings = dto.TrainingIds.Select((id, index) => new ChecklistTraining
            {
                ChecklistId = checklist.Id,
                TrainingId = id,
                OrderIndex = index
            });

            await _unitOfWork.ChecklistTrainings.AddRangeAsync(checklistTrainings);
            await _unitOfWork.SaveChangesAsync();
        }

        return new ChecklistDto
        {
            Id = checklist.Id,
            Title = checklist.Title,
            Description = checklist.Description,
            IsActive = checklist.IsActive,
            CreatedAt = checklist.CreatedAt,
            TrainingCount = dto.TrainingIds.Count
        };
    }

    public async Task<ChecklistDto?> UpdateChecklistAsync(Guid id, UpdateChecklistDto dto)
    {
        var checklist = await _unitOfWork.Checklists.GetByIdAsync(id);
        if (checklist == null) return null;

        if (dto.Title != null) checklist.Title = dto.Title;
        if (dto.Description != null) checklist.Description = dto.Description;
        if (dto.IsActive.HasValue) checklist.IsActive = dto.IsActive.Value;

        _unitOfWork.Checklists.Update(checklist);
        await _unitOfWork.SaveChangesAsync();

        var trainingCount = await _unitOfWork.ChecklistTrainings.CountAsync(ct => ct.ChecklistId == id);

        return new ChecklistDto
        {
            Id = checklist.Id,
            Title = checklist.Title,
            Description = checklist.Description,
            IsActive = checklist.IsActive,
            CreatedAt = checklist.CreatedAt,
            TrainingCount = trainingCount
        };
    }

    public async Task<bool> DeleteChecklistAsync(Guid id)
    {
        var checklist = await _unitOfWork.Checklists.GetByIdAsync(id);
        if (checklist == null) return false;

        _unitOfWork.Checklists.Remove(checklist);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AddTrainingsToChecklistAsync(Guid checklistId, AddTrainingsToChecklistDto dto)
    {
        var checklist = await _unitOfWork.Checklists.GetByIdAsync(checklistId);
        if (checklist == null) return false;

        var existingTrainings = await _unitOfWork.ChecklistTrainings
            .FindAsync(ct => ct.ChecklistId == checklistId);
        var existingTrainingIds = existingTrainings.Select(ct => ct.TrainingId).ToHashSet();

        var maxOrder = existingTrainings.Any() ? existingTrainings.Max(ct => ct.OrderIndex) : -1;

        var newTrainings = dto.TrainingIds
            .Where(id => !existingTrainingIds.Contains(id))
            .Select((id, index) => new ChecklistTraining
            {
                ChecklistId = checklistId,
                TrainingId = id,
                OrderIndex = maxOrder + index + 1
            });

        await _unitOfWork.ChecklistTrainings.AddRangeAsync(newTrainings);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveTrainingFromChecklistAsync(Guid checklistId, Guid trainingId)
    {
        var checklistTraining = await _unitOfWork.ChecklistTrainings
            .FirstOrDefaultAsync(ct => ct.ChecklistId == checklistId && ct.TrainingId == trainingId);

        if (checklistTraining == null) return false;

        _unitOfWork.ChecklistTrainings.Remove(checklistTraining);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}
