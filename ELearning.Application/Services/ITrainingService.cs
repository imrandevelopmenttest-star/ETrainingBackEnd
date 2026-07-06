using ELearning.Application.DTOs.Training;

namespace ELearning.Application.Services;

public interface ITrainingService
{
    Task<IEnumerable<TrainingDto>> GetAllTrainingsAsync(Guid? organizationId = null);
    Task<IEnumerable<TrainingDto>> GetTrainingsByFolderIdAsync(Guid folderId);
    Task<TrainingDetailDto?> GetTrainingByIdAsync(Guid id);
    Task<TrainingDto> CreateTrainingAsync(CreateTrainingDto dto);
    Task<TrainingDto?> UpdateTrainingAsync(Guid id, UpdateTrainingDto dto);
    Task<bool> DeleteTrainingAsync(Guid id);

    // Sections
    Task<IEnumerable<SectionDto>> GetSectionsByTrainingIdAsync(Guid trainingId);
    Task<SectionDetailDto?> GetSectionByIdAsync(Guid id);
    Task<SectionDto> CreateSectionAsync(Guid trainingId, CreateSectionDto dto);
    Task<SectionDto?> UpdateSectionAsync(Guid id, UpdateSectionDto dto);
    Task<bool> DeleteSectionAsync(Guid id);

    // Questions
    Task<IEnumerable<QuestionDto>> GetAllQuestionsAsync(Guid? organizationId = null); // Full Bank (TrainingId = null)
    Task<IEnumerable<QuestionDto>> GetQuestionsByTrainingIdAsync(Guid trainingId); // Current Bank
    Task<IEnumerable<QuestionDto>> GetQuestionsBySectionIdAsync(Guid sectionId);
    Task<QuestionDto?> GetQuestionByIdAsync(Guid id);
    Task<QuestionDto> CreateQuestionAsync(Guid? sectionId, CreateQuestionDto dto);
    Task<QuestionDto?> UpdateQuestionAsync(Guid id, UpdateQuestionDto dto);
    Task<bool> DeleteQuestionAsync(Guid id);
    Task<QuestionDto> CopyQuestionToSectionAsync(Guid questionId, Guid sectionId, Guid trainingId); // Create replica

    // Answers
    Task<AnswerDto> AddAnswerAsync(Guid questionId, CreateAnswerDto dto);
    Task<AnswerDto?> UpdateAnswerAsync(Guid id, UpdateAnswerDto dto);
    Task<bool> DeleteAnswerAsync(Guid id);

    // Section Questions (many-to-many)
    Task<IEnumerable<QuestionDto>> GetSectionQuestionsAsync(Guid sectionId);
    Task<bool> AddQuestionToSectionAsync(Guid sectionId, Guid questionId);
    Task<bool> RemoveQuestionFromSectionAsync(Guid sectionId, Guid questionId);
    Task<bool> IsQuestionInSectionAsync(Guid sectionId, Guid questionId);
    Task ReorderSectionQuestionsAsync(Guid sectionId, List<Guid> questionIds);

    // Section Videos
    Task<IEnumerable<DTOs.Video.VideoDto>> GetSectionVideosAsync(Guid sectionId);
    Task<bool> AddVideoToSectionAsync(Guid sectionId, Guid videoId);
    Task<bool> RemoveVideoFromSectionAsync(Guid sectionId, Guid videoId);
    Task ReorderSectionVideosAsync(Guid sectionId, List<Guid> videoIds);
    Task<DTOs.Video.VideoDto> CopyVideoToSectionAsync(Guid videoId, Guid sectionId, Guid trainingId); // Create copy

    // Section Documents
    Task<IEnumerable<DTOs.Document.DocumentDto>> GetSectionDocumentsAsync(Guid sectionId);
    Task<bool> AddDocumentToSectionAsync(Guid sectionId, Guid documentId);
    Task<bool> RemoveDocumentFromSectionAsync(Guid sectionId, Guid documentId);
    Task ReorderSectionDocumentsAsync(Guid sectionId, List<Guid> documentIds);
    Task<DTOs.Document.DocumentDto> CopyDocumentToSectionAsync(Guid documentId, Guid sectionId, Guid trainingId); // Create copy

    // Unified reorder
    Task ReorderSectionItemsAsync(Guid sectionId, List<SectionItemOrder> items);

    // Clone
    Task<TrainingDto> CloneTrainingAsync(Guid trainingId, string? newTitle = null, Guid? targetOrganizationId = null, string? newCode = null, bool useTransaction = true, bool skipValidation = false, Guid? createdById = null, string? createdByName = null);
}

public class SectionItemOrder
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
}
