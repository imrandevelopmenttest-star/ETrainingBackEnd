using ELearning.Application.DTOs.Folder;

namespace ELearning.Application.Services;

public interface IFolderService
{
    Task<List<FolderDto>> GetAllFoldersAsync(Guid? organizationId = null);
    Task<FolderDto?> GetFolderByIdAsync(Guid id);
    Task<FolderDto> CreateFolderAsync(CreateFolderDto dto, Guid? userId = null);
    Task<FolderDto?> UpdateFolderAsync(Guid id, UpdateFolderDto dto);
    Task<bool> DeleteFolderAsync(Guid id);
    Task<FolderDto?> PublishFolderAsync(Guid id);
    Task<FolderDto?> ArchiveFolderAsync(Guid id);
    Task<FolderDto?> AddTrainingToFolderAsync(Guid folderId, AddTrainingToFolderDto dto);
    Task<bool> RemoveTrainingFromFolderAsync(Guid folderId, Guid trainingId);
    Task<FolderDto?> ReorderTrainingsAsync(Guid folderId, List<Guid> trainingIds);
    Task<FolderDto> CloneFolderAsync(Guid folderId, string? newTitle = null, Guid? userId = null, string? userName = null, Dictionary<Guid, (string? Code, string Title)>? trainingData = null);
}
