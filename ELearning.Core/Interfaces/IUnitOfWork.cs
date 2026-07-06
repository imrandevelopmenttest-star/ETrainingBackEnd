using ELearning.Core.Entities;

namespace ELearning.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Organization> Organizations { get; }
    IRepository<Training> Trainings { get; }
    IRepository<Section> Sections { get; }
    IRepository<Question> Questions { get; }
    IRepository<Answer> Answers { get; }
    IRepository<Checklist> Checklists { get; }
    IRepository<ChecklistTraining> ChecklistTrainings { get; }
    IRepository<UserChecklist> UserChecklists { get; }
    IRepository<UserTraining> UserTrainings { get; }
    IRepository<TrainingAttempt> TrainingAttempts { get; }
    IRepository<SectionAttempt> SectionAttempts { get; }
    IRepository<UserAnswer> UserAnswers { get; }
    IRepository<TrainingResult> TrainingResults { get; }
    IRepository<Folder> Folders { get; }
    IRepository<FolderTraining> FolderTrainings { get; }

    Task<int> SaveChangesAsync();
}
