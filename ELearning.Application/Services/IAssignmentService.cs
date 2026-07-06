using ELearning.Application.DTOs.Assignment;

namespace ELearning.Application.Services;

public interface IAssignmentService
{
    // Checklist assignments
    Task<UserChecklistDto?> AssignChecklistToUserAsync(AssignChecklistDto dto);
    Task<IEnumerable<UserChecklistDto>> GetUserChecklistsAsync(Guid userId);
    Task<IEnumerable<UserChecklistDto>> GetChecklistAssignmentsAsync(Guid checklistId);

    // Training assignments
    Task<UserTrainingDto?> AssignTrainingToUserAsync(AssignTrainingDto dto);
    Task<IEnumerable<UserTrainingDto>> GetUserTrainingsAsync(Guid userId);
    Task<UserTrainingDto?> GetUserTrainingByIdAsync(Guid id);
    Task<IEnumerable<UserTrainingDto>> GetTrainingsByFolderAssignmentAsync(Guid userFolderId);

    // Folder assignments for user
    Task<IEnumerable<UserFolderDto>> GetUserFoldersAsync(Guid userId);

    // Bulk assignments
    Task<BulkAssignmentResultDto> BulkAssignTrainingsAsync(BulkAssignTrainingDto dto);
    Task<BulkAssignmentResultDto> BulkAssignFoldersAsync(BulkAssignFolderDto dto);

    // Get all assignments
    Task<IEnumerable<UserTrainingDto>> GetAllTrainingAssignmentsAsync(Guid? organizationId = null);
    Task<IEnumerable<UserFolderDto>> GetAllFolderAssignmentsAsync(Guid? organizationId = null);

    // Unassign
    Task<bool> UnassignTrainingAsync(Guid userTrainingId);
    Task<bool> UnassignFolderAsync(Guid userFolderId);
}
