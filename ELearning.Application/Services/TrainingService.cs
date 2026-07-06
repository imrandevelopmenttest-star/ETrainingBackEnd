using ELearning.Application.DTOs.Training;
using ELearning.Application.DTOs.Video;
using ELearning.Application.DTOs.Document;
using ELearning.Core.Entities;
using ELearning.Core.Enums;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class TrainingService : ITrainingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _context;
    private readonly IVideoService _videoService;
    private readonly IDocumentService _documentService;

    public TrainingService(IUnitOfWork unitOfWork, AppDbContext context, IVideoService videoService, IDocumentService documentService)
    {
        _unitOfWork = unitOfWork;
        _context = context;
        _videoService = videoService;
        _documentService = documentService;
    }

    public async Task<IEnumerable<TrainingDto>> GetAllTrainingsAsync(Guid? organizationId = null)
    {
        var query = _context.Trainings.AsQueryable();

        // Filter by organization if specified
        if (organizationId.HasValue)
        {
            query = query.Where(t => t.OrganizationId == organizationId.Value);
        }

        // Use projection to calculate counts in SQL - much faster than loading all related data
        var trainings = await query
            .Select(t => new TrainingDto
            {
                Id = t.Id,
                Code = t.Code,
                Title = t.Title,
                Description = t.Description,
                TimeLimitMinutes = t.TimeLimitMinutes,
                PassingScore = t.PassingScore,
                IsActive = t.IsActive,
                Status = t.Status.ToString(),
                IsMaintenanceMode = t.IsMaintenanceMode,
                CreatedAt = t.CreatedAt,
                SectionCount = t.Sections.Count,
                QuestionCount = t.Sections.SelectMany(s => s.Questions).Count(),
                AttemptsAllowed = t.AttemptsAllowed,
                IsMandatory = t.IsMandatory,
                ShowResult = t.ShowResult,
                FastForward = t.FastForward,
                ShowCertificate = t.ShowCertificate,
                HideContinue = t.HideContinue,
                RandomSections = t.RandomSections,
                RandomSectionsCount = t.RandomSectionsCount,
                Validity = t.Validity,
                OrganizationId = t.OrganizationId,
                OrganizationName = t.Organization != null ? t.Organization.Name : null,
                FolderId = t.FolderTrainings.Select(ft => ft.FolderId).FirstOrDefault(),
                CreatedById = t.CreatedById,
                CreatedByName = t.CreatedByName,
                UpdatedById = t.UpdatedById,
                UpdatedByName = t.UpdatedByName
            })
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        return trainings;
    }

    public async Task<IEnumerable<TrainingDto>> GetTrainingsByFolderIdAsync(Guid folderId)
    {
        // Use projection to calculate counts in SQL
        var trainings = await _context.FolderTrainings
            .Where(ft => ft.FolderId == folderId)
            .OrderBy(ft => ft.OrderIndex)
            .Select(ft => new TrainingDto
            {
                Id = ft.Training.Id,
                Code = ft.Training.Code,
                Title = ft.Training.Title,
                Description = ft.Training.Description,
                TimeLimitMinutes = ft.Training.TimeLimitMinutes,
                PassingScore = ft.Training.PassingScore,
                IsActive = ft.Training.IsActive,
                Status = ft.Training.Status.ToString(),
                IsMaintenanceMode = ft.Training.IsMaintenanceMode,
                CreatedAt = ft.Training.CreatedAt,
                SectionCount = ft.Training.Sections.Count,
                QuestionCount = ft.Training.Sections.SelectMany(s => s.Questions).Count(),
                AttemptsAllowed = ft.Training.AttemptsAllowed,
                IsMandatory = ft.Training.IsMandatory,
                ShowResult = ft.Training.ShowResult,
                FastForward = ft.Training.FastForward,
                ShowCertificate = ft.Training.ShowCertificate,
                HideContinue = ft.Training.HideContinue,
                RandomSections = ft.Training.RandomSections,
                RandomSectionsCount = ft.Training.RandomSectionsCount,
                Validity = ft.Training.Validity,
                OrganizationId = ft.Training.OrganizationId,
                OrganizationName = ft.Training.Organization != null ? ft.Training.Organization.Name : null,
                FolderId = ft.FolderId,
                CreatedById = ft.Training.CreatedById,
                CreatedByName = ft.Training.CreatedByName,
                UpdatedById = ft.Training.UpdatedById,
                UpdatedByName = ft.Training.UpdatedByName
            })
            .ToListAsync();

        return trainings;
    }

    private TrainingDto MapToTrainingDto(Training t)
    {
        return new TrainingDto
        {
            Id = t.Id,
            Code = t.Code,
            Title = t.Title,
            Description = t.Description,
            TimeLimitMinutes = t.TimeLimitMinutes,
            PassingScore = t.PassingScore,
            IsActive = t.IsActive,
            Status = t.Status.ToString(),
            IsMaintenanceMode = t.IsMaintenanceMode,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt,
            SectionCount = t.Sections?.Count ?? 0,
            QuestionCount = t.Sections?.Sum(s => s.Questions?.Count ?? 0) ?? 0,
            AttemptsAllowed = t.AttemptsAllowed,
            IsMandatory = t.IsMandatory,
            ShowResult = t.ShowResult,
            FastForward = t.FastForward,
            ShowCertificate = t.ShowCertificate,
            HideContinue = t.HideContinue,
            RandomSections = t.RandomSections,
            RandomSectionsCount = t.RandomSectionsCount,
            Validity = t.Validity,
            OrganizationId = t.OrganizationId,
            OrganizationName = t.Organization?.Name,
            FolderId = t.FolderTrainings?.FirstOrDefault()?.FolderId,
            CreatedById = t.CreatedById,
            CreatedByName = t.CreatedByName,
            UpdatedById = t.UpdatedById,
            UpdatedByName = t.UpdatedByName
        };
    }

    public async Task<TrainingDetailDto?> GetTrainingByIdAsync(Guid id)
    {
        var training = await _context.Trainings
            .Include(t => t.Organization)
            .Include(t => t.Sections.OrderBy(s => s.OrderIndex))
                .ThenInclude(s => s.Questions.OrderBy(q => q.OrderIndex))
                    .ThenInclude(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Include(t => t.FolderTrainings)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (training == null) return null;

        var dto = MapToTrainingDto(training);
        return new TrainingDetailDto
        {
            Id = dto.Id,
            Code = dto.Code,
            Title = dto.Title,
            Description = dto.Description,
            TimeLimitMinutes = dto.TimeLimitMinutes,
            PassingScore = dto.PassingScore,
            IsActive = dto.IsActive,
            Status = dto.Status,
            IsMaintenanceMode = dto.IsMaintenanceMode,
            CreatedAt = dto.CreatedAt,
            UpdatedAt = dto.UpdatedAt,
            SectionCount = dto.SectionCount,
            QuestionCount = dto.QuestionCount,
            AttemptsAllowed = dto.AttemptsAllowed,
            IsMandatory = dto.IsMandatory,
            ShowResult = dto.ShowResult,
            FastForward = dto.FastForward,
            ShowCertificate = dto.ShowCertificate,
            HideContinue = dto.HideContinue,
            RandomSections = dto.RandomSections,
            RandomSectionsCount = dto.RandomSectionsCount,
            Validity = dto.Validity,
            OrganizationId = dto.OrganizationId,
            OrganizationName = dto.OrganizationName,
            CreatedById = dto.CreatedById,
            CreatedByName = dto.CreatedByName,
            UpdatedById = dto.UpdatedById,
            UpdatedByName = dto.UpdatedByName,
            Sections = training.Sections.Select(s => new SectionDto
            {
                Id = s.Id,
                TrainingId = s.TrainingId,
                Title = s.Title,
                Description = s.Description,
                OrderIndex = s.OrderIndex,
                QuestionCount = s.Questions.Count,
                IsMandatory = s.IsMandatory,
                RandomQuestions = s.RandomQuestions,
                RandomQuestionsCount = s.RandomQuestionsCount,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                CreatedById = s.CreatedById,
                CreatedByName = s.CreatedByName,
                UpdatedById = s.UpdatedById,
                UpdatedByName = s.UpdatedByName
            }).ToList()
        };
    }

    public async Task<TrainingDto> CreateTrainingAsync(CreateTrainingDto dto)
    {
        // Check for duplicate training code within the same organization
        if (!string.IsNullOrWhiteSpace(dto.Code))
        {
            var existingTraining = await _context.Trainings
                .FirstOrDefaultAsync(t => t.Code == dto.Code && t.OrganizationId == dto.OrganizationId);

            if (existingTraining != null)
            {
                throw new InvalidOperationException($"Training code '{dto.Code}' already exists. Please use a different code.");
            }
        }

        var training = new Training
        {
            Code = dto.Code,
            Title = dto.Title,
            Description = dto.Description,
            TimeLimitMinutes = dto.TimeLimitMinutes,
            PassingScore = dto.PassingScore,
            IsActive = true,
            AttemptsAllowed = dto.AttemptsAllowed,
            IsMandatory = dto.IsMandatory,
            ShowResult = dto.ShowResult,
            FastForward = dto.FastForward,
            ShowCertificate = dto.ShowCertificate,
            HideContinue = dto.HideContinue,
            RandomSections = dto.RandomSections,
            RandomSectionsCount = dto.RandomSectionsCount,
            Validity = dto.Validity,
            OrganizationId = dto.OrganizationId,
            CreatedById = dto.CreatedById,
            CreatedByName = dto.CreatedByName
        };

        await _unitOfWork.Trainings.AddAsync(training);
        await _unitOfWork.SaveChangesAsync();

        // Add training to folder via join table if folderId is provided
        if (dto.FolderId.HasValue)
        {
            var maxOrderIndex = await _context.FolderTrainings
                .Where(ft => ft.FolderId == dto.FolderId.Value)
                .MaxAsync(ft => (int?)ft.OrderIndex) ?? -1;

            var folderTraining = new FolderTraining
            {
                FolderId = dto.FolderId.Value,
                TrainingId = training.Id,
                OrderIndex = maxOrderIndex + 1
            };
            _context.FolderTrainings.Add(folderTraining);
            await _unitOfWork.SaveChangesAsync();
        }

        return MapToTrainingDto(training);
    }

    public async Task<TrainingDto?> UpdateTrainingAsync(Guid id, UpdateTrainingDto dto)
    {
        var training = await _unitOfWork.Trainings.GetByIdAsync(id);
        if (training == null) return null;

        // Check for duplicate training code if code is being changed
        if (dto.Code != null && dto.Code != training.Code)
        {
            var existingTraining = await _context.Trainings
                .FirstOrDefaultAsync(t => t.Code == dto.Code && t.OrganizationId == training.OrganizationId && t.Id != id);

            if (existingTraining != null)
            {
                throw new InvalidOperationException($"Training code '{dto.Code}' already exists. Please use a different code.");
            }
        }

        if (dto.Code != null) training.Code = dto.Code;
        if (dto.Title != null) training.Title = dto.Title;
        if (dto.Description != null) training.Description = dto.Description;
        if (dto.TimeLimitMinutes.HasValue) training.TimeLimitMinutes = dto.TimeLimitMinutes.Value;
        if (dto.PassingScore.HasValue) training.PassingScore = dto.PassingScore.Value;
        if (dto.IsActive.HasValue) training.IsActive = dto.IsActive.Value;
        if (dto.IsMaintenanceMode.HasValue) training.IsMaintenanceMode = dto.IsMaintenanceMode.Value;
        if (dto.AttemptsAllowed.HasValue) training.AttemptsAllowed = dto.AttemptsAllowed.Value;
        if (dto.IsMandatory.HasValue) training.IsMandatory = dto.IsMandatory.Value;
        if (dto.ShowResult.HasValue) training.ShowResult = dto.ShowResult.Value;
        if (dto.FastForward.HasValue) training.FastForward = dto.FastForward.Value;
        if (dto.ShowCertificate.HasValue) training.ShowCertificate = dto.ShowCertificate.Value;
        if (dto.HideContinue.HasValue) training.HideContinue = dto.HideContinue.Value;
        if (dto.RandomSections.HasValue) training.RandomSections = dto.RandomSections.Value;
        if (dto.RandomSectionsCount.HasValue) training.RandomSectionsCount = dto.RandomSectionsCount.Value;
        if (dto.Validity.HasValue) training.Validity = dto.Validity.Value;

        // Set audit fields
        if (dto.UpdatedById.HasValue) training.UpdatedById = dto.UpdatedById;
        if (dto.UpdatedByName != null) training.UpdatedByName = dto.UpdatedByName;

        _unitOfWork.Trainings.Update(training);
        await _unitOfWork.SaveChangesAsync();

        return MapToTrainingDto(training);
    }

    public async Task<bool> DeleteTrainingAsync(Guid id)
    {
        var training = await _unitOfWork.Trainings.GetByIdAsync(id);
        if (training == null) return false;

        _unitOfWork.Trainings.Remove(training);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    // Sections
    public async Task<IEnumerable<SectionDto>> GetSectionsByTrainingIdAsync(Guid trainingId)
    {
        var sections = await _context.Sections
            .Include(s => s.Questions)
            .Where(s => s.TrainingId == trainingId)
            .OrderBy(s => s.OrderIndex)
            .ToListAsync();

        return sections.Select(s => new SectionDto
        {
            Id = s.Id,
            TrainingId = s.TrainingId,
            Title = s.Title,
            Description = s.Description,
            OrderIndex = s.OrderIndex,
            QuestionCount = s.Questions.Count,
            IsMandatory = s.IsMandatory,
            RandomQuestions = s.RandomQuestions,
            RandomQuestionsCount = s.RandomQuestionsCount,
            CreatedAt = s.CreatedAt,
            UpdatedAt = s.UpdatedAt,
            CreatedById = s.CreatedById,
            CreatedByName = s.CreatedByName,
            UpdatedById = s.UpdatedById,
            UpdatedByName = s.UpdatedByName
        });
    }

    public async Task<SectionDetailDto?> GetSectionByIdAsync(Guid id)
    {
        // Use projection for better performance
        var sectionDto = await _context.Sections
            .AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new SectionDetailDto
            {
                Id = s.Id,
                TrainingId = s.TrainingId,
                Title = s.Title,
                Description = s.Description,
                OrderIndex = s.OrderIndex,
                IsMandatory = s.IsMandatory,
                RandomQuestions = s.RandomQuestions,
                RandomQuestionsCount = s.RandomQuestionsCount,
                QuestionCount = s.Questions.Count,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt,
                CreatedById = s.CreatedById,
                CreatedByName = s.CreatedByName,
                UpdatedById = s.UpdatedById,
                UpdatedByName = s.UpdatedByName,
                Videos = s.SectionVideos.OrderBy(sv => sv.OrderIndex).Select(sv => new SectionVideoDto
                {
                    Id = sv.Id,
                    OrderIndex = sv.OrderIndex,
                    Video = new VideoDto
                    {
                        Id = sv.Video.Id,
                        Title = sv.Video.Title,
                        Description = sv.Video.Description,
                        FileName = sv.Video.FileName,
                        FilePath = sv.Video.FilePath,
                        ContentType = sv.Video.ContentType,
                        FileSize = sv.Video.FileSize,
                        DurationSeconds = sv.Video.DurationSeconds,
                        ThumbnailPath = sv.Video.ThumbnailPath,
                        CreatedAt = sv.Video.CreatedAt
                    }
                }).ToList(),
                Documents = s.SectionDocuments.OrderBy(sd => sd.OrderIndex).Select(sd => new SectionDocumentDto
                {
                    Id = sd.Id,
                    OrderIndex = sd.OrderIndex,
                    Document = new DocumentDto
                    {
                        Id = sd.Document.Id,
                        Title = sd.Document.Title,
                        Description = sd.Document.Description,
                        FileName = sd.Document.FileName,
                        FilePath = sd.Document.FilePath,
                        ContentType = sd.Document.ContentType,
                        FileSize = sd.Document.FileSize,
                        PageCount = sd.Document.PageCount,
                        CreatedAt = sd.Document.CreatedAt
                    }
                }).ToList()
            })
            .FirstOrDefaultAsync();

        if (sectionDto == null) return null;

        // Load questions separately for better performance (avoids complex joins)
        var questions = await _context.Questions
            .AsNoTracking()
            .Where(q => q.SectionId == id)
            .OrderBy(q => q.OrderIndex)
            .Select(q => new QuestionDto
            {
                Id = q.Id,
                TrainingId = q.TrainingId,
                SectionId = q.SectionId,
                SourceQuestionId = q.SourceQuestionId,
                QuestionText = q.QuestionText,
                QuestionType = q.QuestionType.ToString(),
                ParentQuestionId = q.ParentQuestionId,
                ParentAnswerId = q.ParentAnswerId,
                OrderIndex = q.OrderIndex,
                IsMandatory = q.IsMandatory,
                IsScoring = q.IsScoring,
                Answers = q.Answers.OrderBy(a => a.OrderIndex).Select(a => new AnswerDto
                {
                    Id = a.Id,
                    QuestionId = a.QuestionId,
                    AnswerText = a.AnswerText,
                    IsCorrect = a.IsCorrect,
                    OrderIndex = a.OrderIndex
                }).ToList(),
                ChildQuestions = q.ChildQuestions.OrderBy(cq => cq.OrderIndex).Select(cq => new QuestionDto
                {
                    Id = cq.Id,
                    TrainingId = cq.TrainingId,
                    SectionId = cq.SectionId,
                    QuestionText = cq.QuestionText,
                    QuestionType = cq.QuestionType.ToString(),
                    ParentQuestionId = cq.ParentQuestionId,
                    ParentAnswerId = cq.ParentAnswerId,
                    OrderIndex = cq.OrderIndex,
                    IsMandatory = cq.IsMandatory,
                    IsScoring = cq.IsScoring,
                    Answers = cq.Answers.OrderBy(a => a.OrderIndex).Select(a => new AnswerDto
                    {
                        Id = a.Id,
                        QuestionId = a.QuestionId,
                        AnswerText = a.AnswerText,
                        IsCorrect = a.IsCorrect,
                        OrderIndex = a.OrderIndex
                    }).ToList()
                }).ToList()
            })
            .ToListAsync();

        // Only include top-level questions (not child questions)
        sectionDto.Questions = questions.Where(q => q.ParentQuestionId == null).ToList();

        return sectionDto;
    }

    private List<QuestionDto> MapQuestions(List<Question> questions)
    {
        return questions.Select(q => new QuestionDto
        {
            Id = q.Id,
            TrainingId = q.TrainingId,
            SectionId = q.SectionId,
            SourceQuestionId = q.SourceQuestionId,
            QuestionText = q.QuestionText,
            QuestionType = q.QuestionType.ToString(),
            ParentQuestionId = q.ParentQuestionId,
            ParentAnswerId = q.ParentAnswerId,
            OrderIndex = q.OrderIndex,
            IsMandatory = q.IsMandatory,
            IsScoring = q.IsScoring,
            Answers = q.Answers.Select(a => new AnswerDto
            {
                Id = a.Id,
                QuestionId = a.QuestionId,
                AnswerText = a.AnswerText,
                IsCorrect = a.IsCorrect,
                OrderIndex = a.OrderIndex
            }).ToList(),
            ChildQuestions = MapQuestions(q.ChildQuestions.ToList())
        }).ToList();
    }

    public async Task<SectionDto> CreateSectionAsync(Guid trainingId, CreateSectionDto dto)
    {
        // Check for duplicate section name within the same training
        var existingSection = await _context.Sections
            .FirstOrDefaultAsync(s => s.TrainingId == trainingId &&
                                      s.Title.ToLower() == dto.Title.ToLower());

        if (existingSection != null)
        {
            throw new InvalidOperationException($"A section with the name '{dto.Title}' already exists in this training.");
        }

        var section = new Section
        {
            TrainingId = trainingId,
            Title = dto.Title,
            Description = dto.Description,
            OrderIndex = dto.OrderIndex,
            IsMandatory = dto.IsMandatory,
            RandomQuestions = dto.RandomQuestions,
            RandomQuestionsCount = dto.RandomQuestionsCount,
            CreatedById = dto.CreatedById,
            CreatedByName = dto.CreatedByName
        };

        await _unitOfWork.Sections.AddAsync(section);
        await _unitOfWork.SaveChangesAsync();

        return new SectionDto
        {
            Id = section.Id,
            TrainingId = section.TrainingId,
            Title = section.Title,
            Description = section.Description,
            OrderIndex = section.OrderIndex,
            IsMandatory = section.IsMandatory,
            RandomQuestions = section.RandomQuestions,
            RandomQuestionsCount = section.RandomQuestionsCount,
            CreatedAt = section.CreatedAt,
            CreatedById = section.CreatedById,
            CreatedByName = section.CreatedByName
        };
    }

    public async Task<SectionDto?> UpdateSectionAsync(Guid id, UpdateSectionDto dto)
    {
        var section = await _unitOfWork.Sections.GetByIdAsync(id);
        if (section == null) return null;

        // Check for duplicate section name if title is being changed
        if (dto.Title != null && dto.Title.ToLower() != section.Title.ToLower())
        {
            var existingSection = await _context.Sections
                .FirstOrDefaultAsync(s => s.TrainingId == section.TrainingId &&
                                          s.Id != id &&
                                          s.Title.ToLower() == dto.Title.ToLower());

            if (existingSection != null)
            {
                throw new InvalidOperationException($"A section with the name '{dto.Title}' already exists in this training.");
            }
        }

        if (dto.Title != null) section.Title = dto.Title;
        if (dto.Description != null) section.Description = dto.Description;
        if (dto.OrderIndex.HasValue) section.OrderIndex = dto.OrderIndex.Value;
        if (dto.IsMandatory.HasValue) section.IsMandatory = dto.IsMandatory.Value;
        if (dto.RandomQuestions.HasValue) section.RandomQuestions = dto.RandomQuestions.Value;
        if (dto.RandomQuestionsCount.HasValue) section.RandomQuestionsCount = dto.RandomQuestionsCount.Value;

        // Set audit fields
        if (dto.UpdatedById.HasValue) section.UpdatedById = dto.UpdatedById;
        if (dto.UpdatedByName != null) section.UpdatedByName = dto.UpdatedByName;

        _unitOfWork.Sections.Update(section);
        await _unitOfWork.SaveChangesAsync();

        return new SectionDto
        {
            Id = section.Id,
            TrainingId = section.TrainingId,
            Title = section.Title,
            Description = section.Description,
            OrderIndex = section.OrderIndex,
            IsMandatory = section.IsMandatory,
            RandomQuestions = section.RandomQuestions,
            RandomQuestionsCount = section.RandomQuestionsCount,
            CreatedAt = section.CreatedAt,
            UpdatedAt = section.UpdatedAt,
            CreatedById = section.CreatedById,
            CreatedByName = section.CreatedByName,
            UpdatedById = section.UpdatedById,
            UpdatedByName = section.UpdatedByName
        };
    }

    public async Task<bool> DeleteSectionAsync(Guid id)
    {
        var section = await _unitOfWork.Sections.GetByIdAsync(id);
        if (section == null) return false;

        _unitOfWork.Sections.Remove(section);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    // Questions
    public async Task<IEnumerable<QuestionDto>> GetAllQuestionsAsync(Guid? organizationId = null)
    {
        // Full Bank - only parent questions without TrainingId (master questions)
        var parentQuery = _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Where(q => q.ParentQuestionId == null && q.TrainingId == null);

        // Filter by organization if specified (non-SuperAdmin users)
        if (organizationId.HasValue)
        {
            parentQuery = parentQuery.Where(q => q.OrganizationId == organizationId.Value);
        }

        var parentQuestions = await parentQuery
            .OrderByDescending(q => q.CreatedAt)
            .ToListAsync();

        // Get parent question IDs to find their children
        var parentIds = parentQuestions.Select(q => q.Id).ToList();

        // Load child questions (branch questions)
        var childQuestions = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Where(q => q.ParentQuestionId != null && parentIds.Contains(q.ParentQuestionId.Value))
            .OrderBy(q => q.OrderIndex)
            .ToListAsync();

        // Combine all questions
        var allQuestions = parentQuestions.Concat(childQuestions).ToList();

        return MapQuestionsWithChildren(parentQuestions, allQuestions);
    }

    public async Task<IEnumerable<QuestionDto>> GetQuestionsByTrainingIdAsync(Guid trainingId)
    {
        // Current Bank - parent questions associated with this training
        var parentQuestions = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Where(q => q.ParentQuestionId == null && q.TrainingId == trainingId)
            .OrderByDescending(q => q.CreatedAt)
            .ToListAsync();

        // Get parent question IDs to find their children
        var parentIds = parentQuestions.Select(q => q.Id).ToList();

        // Load child questions (branch questions)
        var childQuestions = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Where(q => q.ParentQuestionId != null && parentIds.Contains(q.ParentQuestionId.Value))
            .OrderBy(q => q.OrderIndex)
            .ToListAsync();

        // Combine all questions
        var allQuestions = parentQuestions.Concat(childQuestions).ToList();

        return MapQuestionsWithChildren(parentQuestions, allQuestions);
    }

    public async Task<IEnumerable<QuestionDto>> GetQuestionsBySectionIdAsync(Guid sectionId)
    {
        // Load parent questions in the section
        var parentQuestions = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Where(q => q.SectionId == sectionId && q.ParentQuestionId == null)
            .OrderBy(q => q.OrderIndex)
            .ToListAsync();

        // Get parent question IDs to find their children
        var parentIds = parentQuestions.Select(q => q.Id).ToList();

        // Load child questions (branch questions) - either by SectionId OR by ParentQuestionId
        var childQuestions = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Where(q => q.ParentQuestionId != null &&
                       (q.SectionId == sectionId || parentIds.Contains(q.ParentQuestionId.Value)))
            .OrderBy(q => q.OrderIndex)
            .ToListAsync();

        // Combine all questions
        var allQuestions = parentQuestions.Concat(childQuestions).ToList();

        return MapQuestionsWithChildren(parentQuestions, allQuestions);
    }

    private List<QuestionDto> MapQuestionsWithChildren(List<Question> parentQuestions, List<Question> allQuestions)
    {
        return parentQuestions.Select(q => MapQuestionWithChildren(q, allQuestions)).ToList();
    }

    private QuestionDto MapQuestionWithChildren(Question q, List<Question> allQuestions)
    {
        var childQuestions = allQuestions
            .Where(cq => cq.ParentQuestionId == q.Id)
            .OrderBy(cq => cq.OrderIndex)
            .ToList();

        return new QuestionDto
        {
            Id = q.Id,
            TrainingId = q.TrainingId,
            SectionId = q.SectionId,
            SourceQuestionId = q.SourceQuestionId,
            OrganizationId = q.OrganizationId,
            QuestionText = q.QuestionText,
            QuestionType = q.QuestionType.ToString(),
            ParentQuestionId = q.ParentQuestionId,
            ParentAnswerId = q.ParentAnswerId,
            OrderIndex = q.OrderIndex,
            IsMandatory = q.IsMandatory,
            IsScoring = q.IsScoring,
            Answers = q.Answers.OrderBy(a => a.OrderIndex).Select(a => new AnswerDto
            {
                Id = a.Id,
                QuestionId = a.QuestionId,
                AnswerText = a.AnswerText,
                IsCorrect = a.IsCorrect,
                OrderIndex = a.OrderIndex
            }).ToList(),
            ChildQuestions = childQuestions.Select(cq => MapQuestionWithChildren(cq, allQuestions)).ToList()
        };
    }

    public async Task<QuestionDto?> GetQuestionByIdAsync(Guid id)
    {
        var question = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Include(q => q.ChildQuestions)
                .ThenInclude(cq => cq.Answers)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (question == null) return null;

        return new QuestionDto
        {
            Id = question.Id,
            TrainingId = question.TrainingId,
            SectionId = question.SectionId,
            SourceQuestionId = question.SourceQuestionId,
            OrganizationId = question.OrganizationId,
            QuestionText = question.QuestionText,
            QuestionType = question.QuestionType.ToString(),
            ParentQuestionId = question.ParentQuestionId,
            ParentAnswerId = question.ParentAnswerId,
            OrderIndex = question.OrderIndex,
            IsMandatory = question.IsMandatory,
            IsScoring = question.IsScoring,
            Answers = question.Answers.Select(a => new AnswerDto
            {
                Id = a.Id,
                QuestionId = a.QuestionId,
                AnswerText = a.AnswerText,
                IsCorrect = a.IsCorrect,
                OrderIndex = a.OrderIndex
            }).ToList(),
            ChildQuestions = MapQuestions(question.ChildQuestions.ToList())
        };
    }

    public async Task<QuestionDto> CreateQuestionAsync(Guid? sectionId, CreateQuestionDto dto)
    {
        // If this is a branch question (has ParentQuestionId), inherit SectionId from parent
        var effectiveSectionId = sectionId;
        if (dto.ParentQuestionId.HasValue && !sectionId.HasValue)
        {
            var parentQuestion = await _unitOfWork.Questions.GetByIdAsync(dto.ParentQuestionId.Value);
            if (parentQuestion != null)
            {
                effectiveSectionId = parentQuestion.SectionId;
            }
        }

        var question = new Question
        {
            SectionId = effectiveSectionId,
            QuestionText = dto.QuestionText,
            QuestionType = Enum.Parse<QuestionType>(dto.QuestionType),
            ParentQuestionId = dto.ParentQuestionId,
            ParentAnswerId = dto.ParentAnswerId,
            OrderIndex = dto.OrderIndex,
            IsMandatory = dto.IsMandatory,
            IsScoring = dto.IsScoring,
            OrganizationId = dto.OrganizationId
        };

        await _unitOfWork.Questions.AddAsync(question);
        await _unitOfWork.SaveChangesAsync();

        // Add answers and branch questions
        if (dto.Answers.Any())
        {
            foreach (var answerDto in dto.Answers)
            {
                var answer = new Answer
                {
                    QuestionId = question.Id,
                    AnswerText = answerDto.AnswerText,
                    IsCorrect = answerDto.IsCorrect,
                    OrderIndex = answerDto.OrderIndex
                };

                await _unitOfWork.Answers.AddAsync(answer);
                await _unitOfWork.SaveChangesAsync();

                // Create branch questions for this answer
                if (answerDto.BranchQuestions != null && answerDto.BranchQuestions.Any())
                {
                    foreach (var branchDto in answerDto.BranchQuestions)
                    {
                        var branchQuestion = new Question
                        {
                            SectionId = sectionId,
                            QuestionText = branchDto.QuestionText,
                            QuestionType = QuestionType.SingleSelect,
                            ParentQuestionId = question.Id,
                            ParentAnswerId = answer.Id,
                            OrderIndex = branchDto.OrderIndex,
                            IsMandatory = branchDto.IsMandatory,
                            IsScoring = branchDto.IsScoring,
                            OrganizationId = dto.OrganizationId
                        };

                        await _unitOfWork.Questions.AddAsync(branchQuestion);
                        await _unitOfWork.SaveChangesAsync();

                        // Add branch question answers
                        if (branchDto.Answers.Any())
                        {
                            var branchAnswers = branchDto.Answers.Select(ba => new Answer
                            {
                                QuestionId = branchQuestion.Id,
                                AnswerText = ba.AnswerText,
                                IsCorrect = ba.IsCorrect,
                                OrderIndex = ba.OrderIndex
                            });

                            await _unitOfWork.Answers.AddRangeAsync(branchAnswers);
                            await _unitOfWork.SaveChangesAsync();
                        }
                    }
                }
            }
        }

        return (await GetQuestionByIdAsync(question.Id))!;
    }

    public async Task<QuestionDto?> UpdateQuestionAsync(Guid id, UpdateQuestionDto dto)
    {
        var question = await _context.Questions
            .Include(q => q.Answers)
            .Include(q => q.ChildQuestions)
                .ThenInclude(cq => cq.Answers)
            .FirstOrDefaultAsync(q => q.Id == id);

        if (question == null) return null;

        if (dto.QuestionText != null) question.QuestionText = dto.QuestionText;
        if (dto.QuestionType != null) question.QuestionType = Enum.Parse<QuestionType>(dto.QuestionType);
        if (dto.OrderIndex.HasValue) question.OrderIndex = dto.OrderIndex.Value;
        if (dto.SectionId.HasValue) question.SectionId = dto.SectionId.Value;
        if (dto.IsMandatory.HasValue) question.IsMandatory = dto.IsMandatory.Value;
        if (dto.IsScoring.HasValue) question.IsScoring = dto.IsScoring.Value;

        // If answers are provided, update them
        if (dto.Answers != null)
        {
            // Delete existing child questions and their answers
            foreach (var childQuestion in question.ChildQuestions.ToList())
            {
                _context.Answers.RemoveRange(childQuestion.Answers);
                _context.Questions.Remove(childQuestion);
            }

            // Delete existing answers
            _context.Answers.RemoveRange(question.Answers);
            await _context.SaveChangesAsync();

            // Add new answers and branch questions
            foreach (var answerDto in dto.Answers)
            {
                var answer = new Answer
                {
                    QuestionId = question.Id,
                    AnswerText = answerDto.AnswerText,
                    IsCorrect = answerDto.IsCorrect,
                    OrderIndex = answerDto.OrderIndex
                };

                await _unitOfWork.Answers.AddAsync(answer);
                await _unitOfWork.SaveChangesAsync();

                // Create branch questions for this answer
                if (answerDto.BranchQuestions != null && answerDto.BranchQuestions.Any())
                {
                    foreach (var branchDto in answerDto.BranchQuestions)
                    {
                        var branchQuestion = new Question
                        {
                            SectionId = question.SectionId,
                            TrainingId = question.TrainingId,
                            QuestionText = branchDto.QuestionText,
                            QuestionType = QuestionType.SingleSelect,
                            ParentQuestionId = question.Id,
                            ParentAnswerId = answer.Id,
                            OrderIndex = branchDto.OrderIndex,
                            IsMandatory = branchDto.IsMandatory,
                            IsScoring = branchDto.IsScoring,
                            OrganizationId = question.OrganizationId
                        };

                        await _unitOfWork.Questions.AddAsync(branchQuestion);
                        await _unitOfWork.SaveChangesAsync();

                        // Add branch question answers
                        if (branchDto.Answers.Any())
                        {
                            var branchAnswers = branchDto.Answers.Select(ba => new Answer
                            {
                                QuestionId = branchQuestion.Id,
                                AnswerText = ba.AnswerText,
                                IsCorrect = ba.IsCorrect,
                                OrderIndex = ba.OrderIndex
                            });

                            await _unitOfWork.Answers.AddRangeAsync(branchAnswers);
                            await _unitOfWork.SaveChangesAsync();
                        }
                    }
                }
            }
        }
        else
        {
            _unitOfWork.Questions.Update(question);
            await _unitOfWork.SaveChangesAsync();
        }

        return await GetQuestionByIdAsync(id);
    }

    public async Task<bool> DeleteQuestionAsync(Guid id)
    {
        var question = await _unitOfWork.Questions.GetByIdAsync(id);
        if (question == null) return false;

        // Clear SourceQuestionId on any replicas (so they become independent)
        var replicas = await _context.Questions
            .Where(q => q.SourceQuestionId == id)
            .ToListAsync();

        foreach (var replica in replicas)
        {
            replica.SourceQuestionId = null;
        }

        // Delete child questions (branch questions)
        var childQuestions = await _context.Questions
            .Where(q => q.ParentQuestionId == id)
            .ToListAsync();
        _context.Questions.RemoveRange(childQuestions);

        _unitOfWork.Questions.Remove(question);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    public async Task<QuestionDto> CopyQuestionToSectionAsync(Guid questionId, Guid sectionId, Guid trainingId)
    {
        // Get the source question with answers
        var sourceQuestion = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Include(q => q.ChildQuestions)
                .ThenInclude(cq => cq.Answers)
            .FirstOrDefaultAsync(q => q.Id == questionId);

        if (sourceQuestion == null)
            throw new ArgumentException("Source question not found");

        // Check if this question already exists in this section (same source)
        var existingReplica = await _context.Questions
            .AnyAsync(q => q.SourceQuestionId == questionId && q.SectionId == sectionId);

        if (existingReplica)
            throw new InvalidOperationException("Question already exists in this section");

        // Get max order index for this section
        var maxOrder = await _context.Questions
            .Where(q => q.SectionId == sectionId)
            .MaxAsync(q => (int?)q.OrderIndex) ?? -1;

        // Create replica
        var replica = new Question
        {
            TrainingId = trainingId,
            SectionId = sectionId,
            SourceQuestionId = questionId,
            QuestionText = sourceQuestion.QuestionText,
            QuestionType = sourceQuestion.QuestionType,
            OrderIndex = maxOrder + 1,
            IsMandatory = sourceQuestion.IsMandatory,
            IsScoring = sourceQuestion.IsScoring,
            OrganizationId = sourceQuestion.OrganizationId
        };

        await _unitOfWork.Questions.AddAsync(replica);
        await _unitOfWork.SaveChangesAsync();

        // Map old answer IDs to new answer IDs for branch questions
        var answerIdMapping = new Dictionary<Guid, Guid>();

        // Copy answers
        foreach (var answer in sourceQuestion.Answers)
        {
            var replicaAnswer = new Answer
            {
                QuestionId = replica.Id,
                AnswerText = answer.AnswerText,
                IsCorrect = answer.IsCorrect,
                OrderIndex = answer.OrderIndex
            };
            await _unitOfWork.Answers.AddAsync(replicaAnswer);
            await _unitOfWork.SaveChangesAsync();

            // Store the mapping from old answer ID to new answer ID
            answerIdMapping[answer.Id] = replicaAnswer.Id;
        }

        // Copy child/branch questions if any
        foreach (var childQuestion in sourceQuestion.ChildQuestions)
        {
            var childReplica = new Question
            {
                TrainingId = trainingId,
                SectionId = sectionId,
                SourceQuestionId = childQuestion.Id,
                ParentQuestionId = replica.Id,
                ParentAnswerId = childQuestion.ParentAnswerId.HasValue && answerIdMapping.ContainsKey(childQuestion.ParentAnswerId.Value)
                    ? answerIdMapping[childQuestion.ParentAnswerId.Value]
                    : null,
                QuestionText = childQuestion.QuestionText,
                QuestionType = childQuestion.QuestionType,
                OrderIndex = childQuestion.OrderIndex,
                IsMandatory = childQuestion.IsMandatory,
                IsScoring = childQuestion.IsScoring,
                OrganizationId = childQuestion.OrganizationId
            };

            await _unitOfWork.Questions.AddAsync(childReplica);
            await _unitOfWork.SaveChangesAsync();

            // Copy child answers
            foreach (var childAnswer in childQuestion.Answers)
            {
                var childReplicaAnswer = new Answer
                {
                    QuestionId = childReplica.Id,
                    AnswerText = childAnswer.AnswerText,
                    IsCorrect = childAnswer.IsCorrect,
                    OrderIndex = childAnswer.OrderIndex
                };
                await _unitOfWork.Answers.AddAsync(childReplicaAnswer);
            }
            await _unitOfWork.SaveChangesAsync();
        }

        return (await GetQuestionByIdAsync(replica.Id))!;
    }

    // Answers
    public async Task<AnswerDto> AddAnswerAsync(Guid questionId, CreateAnswerDto dto)
    {
        var answer = new Answer
        {
            QuestionId = questionId,
            AnswerText = dto.AnswerText,
            IsCorrect = dto.IsCorrect,
            OrderIndex = dto.OrderIndex
        };

        await _unitOfWork.Answers.AddAsync(answer);
        await _unitOfWork.SaveChangesAsync();

        return new AnswerDto
        {
            Id = answer.Id,
            QuestionId = answer.QuestionId,
            AnswerText = answer.AnswerText,
            IsCorrect = answer.IsCorrect,
            OrderIndex = answer.OrderIndex
        };
    }

    public async Task<AnswerDto?> UpdateAnswerAsync(Guid id, UpdateAnswerDto dto)
    {
        var answer = await _unitOfWork.Answers.GetByIdAsync(id);
        if (answer == null) return null;

        if (dto.AnswerText != null) answer.AnswerText = dto.AnswerText;
        if (dto.IsCorrect.HasValue) answer.IsCorrect = dto.IsCorrect.Value;
        if (dto.OrderIndex.HasValue) answer.OrderIndex = dto.OrderIndex.Value;

        _unitOfWork.Answers.Update(answer);
        await _unitOfWork.SaveChangesAsync();

        return new AnswerDto
        {
            Id = answer.Id,
            QuestionId = answer.QuestionId,
            AnswerText = answer.AnswerText,
            IsCorrect = answer.IsCorrect,
            OrderIndex = answer.OrderIndex
        };
    }

    public async Task<bool> DeleteAnswerAsync(Guid id)
    {
        var answer = await _unitOfWork.Answers.GetByIdAsync(id);
        if (answer == null) return false;

        _unitOfWork.Answers.Remove(answer);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }

    // Section Questions - questions stored directly with SectionId
    public async Task<IEnumerable<QuestionDto>> GetSectionQuestionsAsync(Guid sectionId)
    {
        // Get questions directly from Questions table where SectionId matches
        var questions = await _context.Questions
            .Include(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Include(q => q.ChildQuestions)
                .ThenInclude(cq => cq.Answers)
            .Where(q => q.SectionId == sectionId && q.ParentQuestionId == null)
            .OrderBy(q => q.OrderIndex)
            .ToListAsync();

        return MapQuestions(questions);
    }

    public async Task<bool> AddQuestionToSectionAsync(Guid sectionId, Guid questionId)
    {
        // Get the section to find the training ID
        var section = await _context.Sections.FindAsync(sectionId);
        if (section == null)
            return false;

        // Check if this question already exists in this section (as a replica)
        var exists = await _context.Questions
            .AnyAsync(q => q.SourceQuestionId == questionId && q.SectionId == sectionId);

        if (exists)
            return false; // Already exists, prevent duplicate

        // Create a copy of the question in this section
        try
        {
            await CopyQuestionToSectionAsync(questionId, sectionId, section.TrainingId);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> RemoveQuestionFromSectionAsync(Guid sectionId, Guid questionId)
    {
        // Find the question replica in this section
        var question = await _context.Questions
            .FirstOrDefaultAsync(q => q.Id == questionId && q.SectionId == sectionId);

        if (question == null)
            return false;

        // Also remove child questions
        var childQuestions = await _context.Questions
            .Where(q => q.ParentQuestionId == questionId)
            .ToListAsync();

        _context.Questions.RemoveRange(childQuestions);
        _context.Questions.Remove(question);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsQuestionInSectionAsync(Guid sectionId, Guid questionId)
    {
        // Check if this question (or a replica of it) exists in this section
        return await _context.Questions
            .AnyAsync(q => q.SectionId == sectionId && (q.Id == questionId || q.SourceQuestionId == questionId));
    }

    public async Task ReorderSectionQuestionsAsync(Guid sectionId, List<Guid> questionIds)
    {
        var questions = await _context.Questions
            .Where(q => q.SectionId == sectionId && q.ParentQuestionId == null)
            .ToListAsync();

        for (int i = 0; i < questionIds.Count; i++)
        {
            var q = questions.FirstOrDefault(x => x.Id == questionIds[i]);
            if (q != null)
            {
                q.OrderIndex = i;
            }
        }

        await _context.SaveChangesAsync();
    }

    // Section Videos
    public async Task<IEnumerable<VideoDto>> GetSectionVideosAsync(Guid sectionId)
    {
        var sectionVideos = await _context.SectionVideos
            .Include(sv => sv.Video)
            .Where(sv => sv.SectionId == sectionId)
            .OrderBy(sv => sv.OrderIndex)
            .ToListAsync();

        return sectionVideos.Select(sv => new VideoDto
        {
            Id = sv.Video.Id,
            Title = sv.Video.Title,
            Description = sv.Video.Description,
            FileName = sv.Video.FileName,
            FilePath = sv.Video.FilePath,
            ContentType = sv.Video.ContentType,
            FileSize = sv.Video.FileSize,
            DurationSeconds = sv.Video.DurationSeconds,
            ThumbnailPath = sv.Video.ThumbnailPath,
            FolderId = sv.Video.FolderId,
            CreatedAt = sv.Video.CreatedAt
        }).ToList();
    }

    public async Task<bool> AddVideoToSectionAsync(Guid sectionId, Guid videoId)
    {
        var exists = await _context.SectionVideos
            .AnyAsync(sv => sv.SectionId == sectionId && sv.VideoId == videoId);

        if (exists)
            return false;

        var maxOrder = await _context.SectionVideos
            .Where(sv => sv.SectionId == sectionId)
            .MaxAsync(sv => (int?)sv.OrderIndex) ?? -1;

        var sectionVideo = new SectionVideo
        {
            SectionId = sectionId,
            VideoId = videoId,
            OrderIndex = maxOrder + 1
        };

        _context.SectionVideos.Add(sectionVideo);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveVideoFromSectionAsync(Guid sectionId, Guid videoId)
    {
        var sectionVideo = await _context.SectionVideos
            .FirstOrDefaultAsync(sv => sv.SectionId == sectionId && sv.VideoId == videoId);

        if (sectionVideo == null)
            return false;

        _context.SectionVideos.Remove(sectionVideo);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task ReorderSectionVideosAsync(Guid sectionId, List<Guid> videoIds)
    {
        var sectionVideos = await _context.SectionVideos
            .Where(sv => sv.SectionId == sectionId)
            .ToListAsync();

        for (int i = 0; i < videoIds.Count; i++)
        {
            var sv = sectionVideos.FirstOrDefault(x => x.VideoId == videoIds[i]);
            if (sv != null)
            {
                sv.OrderIndex = i;
            }
        }

        await _context.SaveChangesAsync();
    }

    // Section Documents
    public async Task<IEnumerable<DocumentDto>> GetSectionDocumentsAsync(Guid sectionId)
    {
        var sectionDocuments = await _context.SectionDocuments
            .Include(sd => sd.Document)
            .Where(sd => sd.SectionId == sectionId)
            .OrderBy(sd => sd.OrderIndex)
            .ToListAsync();

        return sectionDocuments.Select(sd => new DocumentDto
        {
            Id = sd.Document.Id,
            Title = sd.Document.Title,
            Description = sd.Document.Description,
            FileName = sd.Document.FileName,
            FilePath = sd.Document.FilePath,
            ContentType = sd.Document.ContentType,
            FileSize = sd.Document.FileSize,
            PageCount = sd.Document.PageCount,
            FolderId = sd.Document.FolderId,
            CreatedAt = sd.Document.CreatedAt
        }).ToList();
    }

    public async Task<bool> AddDocumentToSectionAsync(Guid sectionId, Guid documentId)
    {
        var exists = await _context.SectionDocuments
            .AnyAsync(sd => sd.SectionId == sectionId && sd.DocumentId == documentId);

        if (exists)
            return false;

        var maxOrder = await _context.SectionDocuments
            .Where(sd => sd.SectionId == sectionId)
            .MaxAsync(sd => (int?)sd.OrderIndex) ?? -1;

        var sectionDocument = new SectionDocument
        {
            SectionId = sectionId,
            DocumentId = documentId,
            OrderIndex = maxOrder + 1
        };

        _context.SectionDocuments.Add(sectionDocument);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveDocumentFromSectionAsync(Guid sectionId, Guid documentId)
    {
        var sectionDocument = await _context.SectionDocuments
            .FirstOrDefaultAsync(sd => sd.SectionId == sectionId && sd.DocumentId == documentId);

        if (sectionDocument == null)
            return false;

        _context.SectionDocuments.Remove(sectionDocument);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task ReorderSectionDocumentsAsync(Guid sectionId, List<Guid> documentIds)
    {
        var sectionDocuments = await _context.SectionDocuments
            .Where(sd => sd.SectionId == sectionId)
            .ToListAsync();

        for (int i = 0; i < documentIds.Count; i++)
        {
            var sd = sectionDocuments.FirstOrDefault(x => x.DocumentId == documentIds[i]);
            if (sd != null)
            {
                sd.OrderIndex = i;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task<VideoDto> CopyVideoToSectionAsync(Guid videoId, Guid sectionId, Guid trainingId)
    {
        return await _videoService.CopyVideoToSectionAsync(videoId, sectionId, trainingId);
    }

    public async Task<DocumentDto> CopyDocumentToSectionAsync(Guid documentId, Guid sectionId, Guid trainingId)
    {
        return await _documentService.CopyDocumentToSectionAsync(documentId, sectionId, trainingId);
    }

    public async Task ReorderSectionItemsAsync(Guid sectionId, List<SectionItemOrder> items)
    {
        // Questions are stored directly in Questions table
        var questions = await _context.Questions
            .Where(q => q.SectionId == sectionId && q.ParentQuestionId == null)
            .ToListAsync();

        var sectionVideos = await _context.SectionVideos
            .Where(sv => sv.SectionId == sectionId)
            .ToListAsync();

        var sectionDocuments = await _context.SectionDocuments
            .Where(sd => sd.SectionId == sectionId)
            .ToListAsync();

        foreach (var item in items)
        {
            switch (item.Type.ToLower())
            {
                case "question":
                    var q = questions.FirstOrDefault(x => x.Id == item.Id);
                    if (q != null) q.OrderIndex = item.OrderIndex;
                    break;
                case "video":
                    var sv = sectionVideos.FirstOrDefault(x => x.VideoId == item.Id);
                    if (sv != null) sv.OrderIndex = item.OrderIndex;
                    break;
                case "document":
                    var sd = sectionDocuments.FirstOrDefault(x => x.DocumentId == item.Id);
                    if (sd != null) sd.OrderIndex = item.OrderIndex;
                    break;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task<TrainingDto> CloneTrainingAsync(Guid trainingId, string? newTitle = null, Guid? targetOrganizationId = null, string? newCode = null, bool useTransaction = true, bool skipValidation = false, Guid? createdById = null, string? createdByName = null)
    {
        Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction = null;
        if (useTransaction)
        {
            transaction = await _context.Database.BeginTransactionAsync();
        }
        try
        {
            // Load source training with all related data
            var sourceTraining = await _context.Trainings
                .Include(t => t.Sections.OrderBy(s => s.OrderIndex))
                    .ThenInclude(s => s.Questions.OrderBy(q => q.OrderIndex))
                        .ThenInclude(q => q.Answers.OrderBy(a => a.OrderIndex))
                .Include(t => t.Sections)
                    .ThenInclude(s => s.Questions)
                        .ThenInclude(q => q.ChildQuestions)
                            .ThenInclude(cq => cq.Answers)
                .FirstOrDefaultAsync(t => t.Id == trainingId);

            if (sourceTraining == null)
                throw new ArgumentException("Training not found");

            // Determine target organization
            var targetOrgId = targetOrganizationId ?? sourceTraining.OrganizationId;

            // Use provided code or source code
            var clonedCode = !string.IsNullOrWhiteSpace(newCode) ? newCode : sourceTraining.Code;

            // Use provided title or source title
            var clonedTitle = !string.IsNullOrWhiteSpace(newTitle) ? newTitle : sourceTraining.Title;

            // Skip validation if already done by caller (batch validation)
            if (!skipValidation)
            {
                // Check if training with same code already exists for the target organization
                var existingTrainingByCode = await _context.Trainings
                    .FirstOrDefaultAsync(t => t.Code == clonedCode && t.OrganizationId == targetOrgId);

                if (existingTrainingByCode != null)
                    throw new InvalidOperationException($"Training code '{clonedCode}' already exists for this organization");

                // Check if training with same title already exists for the target organization
                var existingTrainingByTitle = await _context.Trainings
                    .FirstOrDefaultAsync(t => t.Title == clonedTitle && t.OrganizationId == targetOrgId);

                if (existingTrainingByTitle != null)
                    throw new InvalidOperationException($"Training title '{clonedTitle}' already exists for this organization");
            }

            // Create cloned training
            var clonedTraining = new Training
            {
                Code = clonedCode,
                Title = clonedTitle,
                Description = sourceTraining.Description,
                TimeLimitMinutes = sourceTraining.TimeLimitMinutes,
                PassingScore = sourceTraining.PassingScore,
                IsActive = true,
                AttemptsAllowed = sourceTraining.AttemptsAllowed,
                IsMandatory = sourceTraining.IsMandatory,
                ShowResult = sourceTraining.ShowResult,
                FastForward = sourceTraining.FastForward,
                ShowCertificate = sourceTraining.ShowCertificate,
                HideContinue = sourceTraining.HideContinue,
                RandomSections = sourceTraining.RandomSections,
                RandomSectionsCount = sourceTraining.RandomSectionsCount,
                Validity = sourceTraining.Validity,
                OrganizationId = targetOrgId,
                CreatedById = createdById,
                CreatedByName = createdByName
            };

            await _unitOfWork.Trainings.AddAsync(clonedTraining);

            // Pre-load all section videos and documents to avoid queries in loop
            var allSourceSectionIds = sourceTraining.Sections.Select(s => s.Id).ToList();

            var allSectionVideos = await _context.SectionVideos
                .Include(sv => sv.Video)
                .Where(sv => allSourceSectionIds.Contains(sv.SectionId))
                .ToListAsync();

            var allSectionDocuments = await _context.SectionDocuments
                .Include(sd => sd.Document)
                .Where(sd => allSourceSectionIds.Contains(sd.SectionId))
                .ToListAsync();

            // Clone sections with pre-generated IDs
            foreach (var sourceSection in sourceTraining.Sections.OrderBy(s => s.OrderIndex))
            {
                var clonedSectionId = Guid.NewGuid();
                var clonedSection = new Section
                {
                    Id = clonedSectionId,
                    TrainingId = clonedTraining.Id,
                    Title = sourceSection.Title,
                    Description = sourceSection.Description,
                    OrderIndex = sourceSection.OrderIndex,
                    IsMandatory = sourceSection.IsMandatory,
                    RandomQuestions = sourceSection.RandomQuestions,
                    RandomQuestionsCount = sourceSection.RandomQuestionsCount,
                    CreatedById = createdById,
                    CreatedByName = createdByName
                };

                await _unitOfWork.Sections.AddAsync(clonedSection);

                // Clone questions (only parent questions, not children)
                var parentQuestions = sourceSection.Questions
                    .Where(q => q.ParentQuestionId == null)
                    .OrderBy(q => q.OrderIndex)
                    .ToList();

                foreach (var sourceQuestion in parentQuestions)
                {
                    CloneQuestionRecursivelySync(sourceQuestion, clonedSectionId, clonedTraining.Id);
                }

                // Clone section videos
                var sectionVideos = allSectionVideos.Where(sv => sv.SectionId == sourceSection.Id).OrderBy(sv => sv.OrderIndex);

                foreach (var sectionVideo in sectionVideos)
                {
                    var clonedVideoId = Guid.NewGuid();
                    var clonedVideo = new Video
                    {
                        Id = clonedVideoId,
                        Title = sectionVideo.Video.Title,
                        Description = sectionVideo.Video.Description,
                        FileName = sectionVideo.Video.FileName,
                        FilePath = sectionVideo.Video.FilePath,
                        ContentType = sectionVideo.Video.ContentType,
                        FileSize = sectionVideo.Video.FileSize,
                        DurationSeconds = sectionVideo.Video.DurationSeconds,
                        ThumbnailPath = sectionVideo.Video.ThumbnailPath,
                        FolderId = sectionVideo.Video.FolderId,
                        OrganizationId = sectionVideo.Video.OrganizationId,
                        TrainingId = clonedTraining.Id,
                        SectionId = clonedSectionId,
                        SourceVideoId = sectionVideo.Video.SourceVideoId ?? sectionVideo.Video.Id
                    };

                    _context.Videos.Add(clonedVideo);

                    var clonedSectionVideo = new SectionVideo
                    {
                        SectionId = clonedSectionId,
                        VideoId = clonedVideoId,
                        OrderIndex = sectionVideo.OrderIndex
                    };
                    _context.SectionVideos.Add(clonedSectionVideo);
                }

                // Clone section documents
                var sectionDocuments = allSectionDocuments.Where(sd => sd.SectionId == sourceSection.Id).OrderBy(sd => sd.OrderIndex);

                foreach (var sectionDocument in sectionDocuments)
                {
                    var clonedDocumentId = Guid.NewGuid();
                    var clonedDocument = new Document
                    {
                        Id = clonedDocumentId,
                        Title = sectionDocument.Document.Title,
                        Description = sectionDocument.Document.Description,
                        FileName = sectionDocument.Document.FileName,
                        FilePath = sectionDocument.Document.FilePath,
                        ContentType = sectionDocument.Document.ContentType,
                        FileSize = sectionDocument.Document.FileSize,
                        PageCount = sectionDocument.Document.PageCount,
                        FolderId = sectionDocument.Document.FolderId,
                        OrganizationId = sectionDocument.Document.OrganizationId,
                        TrainingId = clonedTraining.Id,
                        SectionId = clonedSectionId,
                        SourceDocumentId = sectionDocument.Document.SourceDocumentId ?? sectionDocument.Document.Id
                    };

                    _context.Documents.Add(clonedDocument);

                    var clonedSectionDocument = new SectionDocument
                    {
                        SectionId = clonedSectionId,
                        DocumentId = clonedDocumentId,
                        OrderIndex = sectionDocument.OrderIndex
                    };
                    _context.SectionDocuments.Add(clonedSectionDocument);
                }
            }

            // Single SaveChanges for all entities
            await _unitOfWork.SaveChangesAsync();

            if (transaction != null)
            {
                await transaction.CommitAsync();
            }

            return MapToTrainingDto(clonedTraining);
        }
        catch
        {
            if (transaction != null)
            {
                await transaction.RollbackAsync();
            }
            throw;
        }
        finally
        {
            transaction?.Dispose();
        }
    }

    private async Task CloneQuestionRecursivelyAsync(Question sourceQuestion, Guid sectionId, Guid trainingId)
    {
        // Create cloned question (new standalone copy, not a replica)
        var clonedQuestion = new Question
        {
            TrainingId = trainingId,
            SectionId = sectionId,
            SourceQuestionId = null, // Independent copy
            QuestionText = sourceQuestion.QuestionText,
            QuestionType = sourceQuestion.QuestionType,
            OrderIndex = sourceQuestion.OrderIndex,
            IsMandatory = sourceQuestion.IsMandatory,
            IsScoring = sourceQuestion.IsScoring,
            OrganizationId = sourceQuestion.OrganizationId
        };

        await _unitOfWork.Questions.AddAsync(clonedQuestion);
        await _unitOfWork.SaveChangesAsync();

        // Map old answer IDs to new answer IDs for branch questions
        var answerIdMapping = new Dictionary<Guid, Guid>();

        // Clone answers
        foreach (var sourceAnswer in sourceQuestion.Answers.OrderBy(a => a.OrderIndex))
        {
            var clonedAnswer = new Answer
            {
                QuestionId = clonedQuestion.Id,
                AnswerText = sourceAnswer.AnswerText,
                IsCorrect = sourceAnswer.IsCorrect,
                OrderIndex = sourceAnswer.OrderIndex
            };

            await _unitOfWork.Answers.AddAsync(clonedAnswer);
            await _unitOfWork.SaveChangesAsync();

            answerIdMapping[sourceAnswer.Id] = clonedAnswer.Id;
        }

        // Clone child/branch questions
        var childQuestions = sourceQuestion.ChildQuestions?.OrderBy(q => q.OrderIndex).ToList() ?? new List<Question>();
        foreach (var childQuestion in childQuestions)
        {
            var clonedChildQuestion = new Question
            {
                TrainingId = trainingId,
                SectionId = sectionId,
                SourceQuestionId = null, // Independent copy
                ParentQuestionId = clonedQuestion.Id,
                ParentAnswerId = childQuestion.ParentAnswerId.HasValue && answerIdMapping.ContainsKey(childQuestion.ParentAnswerId.Value)
                    ? answerIdMapping[childQuestion.ParentAnswerId.Value]
                    : null,
                QuestionText = childQuestion.QuestionText,
                QuestionType = childQuestion.QuestionType,
                OrderIndex = childQuestion.OrderIndex,
                IsMandatory = childQuestion.IsMandatory,
                IsScoring = childQuestion.IsScoring,
                OrganizationId = childQuestion.OrganizationId
            };

            await _unitOfWork.Questions.AddAsync(clonedChildQuestion);
            await _unitOfWork.SaveChangesAsync();

            // Clone child question's answers
            foreach (var childAnswer in childQuestion.Answers.OrderBy(a => a.OrderIndex))
            {
                var clonedChildAnswer = new Answer
                {
                    QuestionId = clonedChildQuestion.Id,
                    AnswerText = childAnswer.AnswerText,
                    IsCorrect = childAnswer.IsCorrect,
                    OrderIndex = childAnswer.OrderIndex
                };

                await _unitOfWork.Answers.AddAsync(clonedChildAnswer);
            }
            await _unitOfWork.SaveChangesAsync();
        }
    }

    // Optimized version that doesn't call SaveChangesAsync (for batch operations)
    private void CloneQuestionRecursivelySync(Question sourceQuestion, Guid sectionId, Guid trainingId)
    {
        var clonedQuestionId = Guid.NewGuid();
        var clonedQuestion = new Question
        {
            Id = clonedQuestionId,
            TrainingId = trainingId,
            SectionId = sectionId,
            SourceQuestionId = null,
            QuestionText = sourceQuestion.QuestionText,
            QuestionType = sourceQuestion.QuestionType,
            OrderIndex = sourceQuestion.OrderIndex,
            IsMandatory = sourceQuestion.IsMandatory,
            IsScoring = sourceQuestion.IsScoring,
            OrganizationId = sourceQuestion.OrganizationId
        };

        _context.Questions.Add(clonedQuestion);

        // Map old answer IDs to new answer IDs for branch questions
        var answerIdMapping = new Dictionary<Guid, Guid>();

        // Clone answers with pre-generated IDs
        foreach (var sourceAnswer in sourceQuestion.Answers.OrderBy(a => a.OrderIndex))
        {
            var clonedAnswerId = Guid.NewGuid();
            var clonedAnswer = new Answer
            {
                Id = clonedAnswerId,
                QuestionId = clonedQuestionId,
                AnswerText = sourceAnswer.AnswerText,
                IsCorrect = sourceAnswer.IsCorrect,
                OrderIndex = sourceAnswer.OrderIndex
            };

            _context.Answers.Add(clonedAnswer);
            answerIdMapping[sourceAnswer.Id] = clonedAnswerId;
        }

        // Clone child/branch questions
        var childQuestions = sourceQuestion.ChildQuestions?.OrderBy(q => q.OrderIndex).ToList() ?? new List<Question>();
        foreach (var childQuestion in childQuestions)
        {
            var clonedChildQuestionId = Guid.NewGuid();
            var clonedChildQuestion = new Question
            {
                Id = clonedChildQuestionId,
                TrainingId = trainingId,
                SectionId = sectionId,
                SourceQuestionId = null,
                ParentQuestionId = clonedQuestionId,
                ParentAnswerId = childQuestion.ParentAnswerId.HasValue && answerIdMapping.ContainsKey(childQuestion.ParentAnswerId.Value)
                    ? answerIdMapping[childQuestion.ParentAnswerId.Value]
                    : null,
                QuestionText = childQuestion.QuestionText,
                QuestionType = childQuestion.QuestionType,
                OrderIndex = childQuestion.OrderIndex,
                IsMandatory = childQuestion.IsMandatory,
                IsScoring = childQuestion.IsScoring,
                OrganizationId = childQuestion.OrganizationId
            };

            _context.Questions.Add(clonedChildQuestion);

            // Clone child question's answers
            foreach (var childAnswer in childQuestion.Answers.OrderBy(a => a.OrderIndex))
            {
                var clonedChildAnswer = new Answer
                {
                    Id = Guid.NewGuid(),
                    QuestionId = clonedChildQuestionId,
                    AnswerText = childAnswer.AnswerText,
                    IsCorrect = childAnswer.IsCorrect,
                    OrderIndex = childAnswer.OrderIndex
                };

                _context.Answers.Add(clonedChildAnswer);
            }
        }
    }

}
