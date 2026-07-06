using ELearning.Core.Entities;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;

namespace ELearning.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private bool _disposed;

    private IRepository<User>? _users;
    private IRepository<Organization>? _organizations;
    private IRepository<Training>? _trainings;
    private IRepository<Section>? _sections;
    private IRepository<Question>? _questions;
    private IRepository<Answer>? _answers;
    private IRepository<Checklist>? _checklists;
    private IRepository<ChecklistTraining>? _checklistTrainings;
    private IRepository<UserChecklist>? _userChecklists;
    private IRepository<UserTraining>? _userTrainings;
    private IRepository<TrainingAttempt>? _trainingAttempts;
    private IRepository<SectionAttempt>? _sectionAttempts;
    private IRepository<UserAnswer>? _userAnswers;
    private IRepository<TrainingResult>? _trainingResults;
    private IRepository<Folder>? _folders;
    private IRepository<FolderTraining>? _folderTrainings;

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public IRepository<User> Users => _users ??= new Repository<User>(_context);
    public IRepository<Organization> Organizations => _organizations ??= new Repository<Organization>(_context);
    public IRepository<Training> Trainings => _trainings ??= new Repository<Training>(_context);
    public IRepository<Section> Sections => _sections ??= new Repository<Section>(_context);
    public IRepository<Question> Questions => _questions ??= new Repository<Question>(_context);
    public IRepository<Answer> Answers => _answers ??= new Repository<Answer>(_context);
    public IRepository<Checklist> Checklists => _checklists ??= new Repository<Checklist>(_context);
    public IRepository<ChecklistTraining> ChecklistTrainings => _checklistTrainings ??= new Repository<ChecklistTraining>(_context);
    public IRepository<UserChecklist> UserChecklists => _userChecklists ??= new Repository<UserChecklist>(_context);
    public IRepository<UserTraining> UserTrainings => _userTrainings ??= new Repository<UserTraining>(_context);
    public IRepository<TrainingAttempt> TrainingAttempts => _trainingAttempts ??= new Repository<TrainingAttempt>(_context);
    public IRepository<SectionAttempt> SectionAttempts => _sectionAttempts ??= new Repository<SectionAttempt>(_context);
    public IRepository<UserAnswer> UserAnswers => _userAnswers ??= new Repository<UserAnswer>(_context);
    public IRepository<TrainingResult> TrainingResults => _trainingResults ??= new Repository<TrainingResult>(_context);
    public IRepository<Folder> Folders => _folders ??= new Repository<Folder>(_context);
    public IRepository<FolderTraining> FolderTrainings => _folderTrainings ??= new Repository<FolderTraining>(_context);

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _context.Dispose();
        }
        _disposed = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
