using ELearning.Application.DTOs.Checklist;

namespace ELearning.Application.Services;

public interface IChecklistService
{
    Task<IEnumerable<ChecklistDto>> GetAllChecklistsAsync();
    Task<ChecklistDetailDto?> GetChecklistByIdAsync(Guid id);
    Task<ChecklistDto> CreateChecklistAsync(CreateChecklistDto dto);
    Task<ChecklistDto?> UpdateChecklistAsync(Guid id, UpdateChecklistDto dto);
    Task<bool> DeleteChecklistAsync(Guid id);
    Task<bool> AddTrainingsToChecklistAsync(Guid checklistId, AddTrainingsToChecklistDto dto);
    Task<bool> RemoveTrainingFromChecklistAsync(Guid checklistId, Guid trainingId);
}
