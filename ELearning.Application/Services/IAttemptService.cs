using ELearning.Application.DTOs.Attempt;
using ELearning.Application.DTOs.Result;

namespace ELearning.Application.Services;

public interface IAttemptService
{
    Task<TrainingAttemptDto?> StartAttemptAsync(Guid userTrainingId);
    Task<AttemptDetailDto?> GetAttemptAsync(Guid attemptId, int? sectionIndex = null);
    Task<ResumeAttemptDto?> ResumeAttemptAsync(Guid attemptId);
    Task<SectionAttemptDto?> StartSectionAsync(Guid attemptId, Guid sectionId);
    Task<bool> SubmitSectionAsync(SubmitSectionDto dto);
    Task<TrainingResultDto?> TimeoutAttemptAsync(Guid attemptId);
    Task<TrainingAttemptDto?> GetInProgressAttemptAsync(Guid userId, Guid trainingId);
    Task<IEnumerable<TrainingAttemptDto>> GetUserAttemptsAsync(Guid userId);
}
