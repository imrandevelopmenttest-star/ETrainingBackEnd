using ELearning.Application.DTOs.Attempt;
using ELearning.Application.DTOs.Document;
using ELearning.Application.DTOs.Result;
using ELearning.Application.DTOs.Training;
using ELearning.Application.DTOs.Video;
using ELearning.Core.Entities;
using ELearning.Core.Enums;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Application.Services;

public class AttemptService : IAttemptService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _context;

    public AttemptService(IUnitOfWork unitOfWork, AppDbContext context)
    {
        _unitOfWork = unitOfWork;
        _context = context;
    }

    public async Task<TrainingAttemptDto?> StartAttemptAsync(Guid userTrainingId)
    {
        var userTraining = await _context.UserTrainings
            .Include(ut => ut.Training)
                .ThenInclude(t => t.Sections.OrderBy(s => s.OrderIndex))
                    .ThenInclude(s => s.Questions)
            .FirstOrDefaultAsync(ut => ut.Id == userTrainingId);

        if (userTraining == null) return null;

        // Check if there's already an in-progress attempt
        var existingAttempt = await _context.TrainingAttempts
            .FirstOrDefaultAsync(ta => ta.UserTrainingId == userTrainingId && ta.Status == AttemptStatus.InProgress);

        if (existingAttempt != null)
        {
            return await GetAttemptDtoAsync(existingAttempt.Id);
        }

        var training = userTraining.Training;
        var allSections = training.Sections.OrderBy(s => s.OrderIndex).ToList();
        var random = new Random();

        // Apply random sections logic
        List<Section> sectionsToUse;
        if (training.RandomSections)
        {
            if (training.RandomSectionsCount > 0 && training.RandomSectionsCount < allSections.Count)
            {
                // Randomly select specific number of sections
                sectionsToUse = allSections.OrderBy(_ => random.Next()).Take(training.RandomSectionsCount).ToList();
            }
            else
            {
                // Shuffle all sections randomly
                sectionsToUse = allSections.OrderBy(_ => random.Next()).ToList();
            }
        }
        else
        {
            // Use sections in defined order
            sectionsToUse = allSections;
        }

        var firstSection = sectionsToUse.FirstOrDefault();

        // Create new attempt
        var attempt = new TrainingAttempt
        {
            UserTrainingId = userTrainingId,
            StartedAt = DateTime.UtcNow,
            CurrentSectionId = firstSection?.Id,
            Status = AttemptStatus.InProgress
        };

        await _unitOfWork.TrainingAttempts.AddAsync(attempt);

        // Update user training status
        userTraining.Status = AssignmentStatus.InProgress;
        _unitOfWork.UserTrainings.Update(userTraining);

        await _unitOfWork.SaveChangesAsync();

        // Create section attempts for selected sections with new order index and random questions
        var sectionAttempts = sectionsToUse.Select((section, index) =>
        {
            // Get parent questions only (those without a parent)
            var parentQuestions = section.Questions
                .Where(q => q.ParentQuestionId == null)
                .OrderBy(q => q.OrderIndex)
                .ToList();

            // Apply random questions logic for this section
            string? selectedQuestionIds = null;
            if (section.RandomQuestions && parentQuestions.Count > 0)
            {
                List<Question> selectedQuestions;
                if (section.RandomQuestionsCount.HasValue && section.RandomQuestionsCount.Value > 0
                    && section.RandomQuestionsCount.Value < parentQuestions.Count)
                {
                    // Randomly select specific number of questions
                    selectedQuestions = parentQuestions.OrderBy(_ => random.Next())
                        .Take(section.RandomQuestionsCount.Value).ToList();
                }
                else
                {
                    // Shuffle all questions randomly
                    selectedQuestions = parentQuestions.OrderBy(_ => random.Next()).ToList();
                }
                selectedQuestionIds = string.Join(",", selectedQuestions.Select(q => q.Id));
            }

            return new SectionAttempt
            {
                TrainingAttemptId = attempt.Id,
                SectionId = section.Id,
                OrderIndex = index,
                SelectedQuestionIds = selectedQuestionIds,
                Status = index == 0 ? SectionAttemptStatus.InProgress : SectionAttemptStatus.NotStarted,
                StartedAt = index == 0 ? DateTime.UtcNow : null
            };
        }).ToList();

        await _unitOfWork.SectionAttempts.AddRangeAsync(sectionAttempts);
        await _unitOfWork.SaveChangesAsync();

        return await GetAttemptDtoAsync(attempt.Id);
    }

    public async Task<AttemptDetailDto?> GetAttemptAsync(Guid attemptId, int? sectionIndex = null)
    {
        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.Training)
                    .ThenInclude(t => t.Sections)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.Questions)
                        .ThenInclude(q => q.Answers)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.Questions)
                        .ThenInclude(q => q.ChildQuestions)
                            .ThenInclude(cq => cq.Answers)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.SectionVideos)
                        .ThenInclude(sv => sv.Video)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.SectionDocuments)
                        .ThenInclude(sd => sd.Document)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.UserAnswers)
            .AsSplitQuery()
            .FirstOrDefaultAsync(ta => ta.Id == attemptId);

        if (attempt == null) return null;

        var training = attempt.UserTraining.Training;
        var timeLimitSeconds = training.TimeLimitMinutes * 60;
        var elapsedSeconds = (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds;
        var remainingSeconds = Math.Max(0, timeLimitSeconds - elapsedSeconds);

        // Get ordered section attempts - use attempt's OrderIndex for random sections support
        var orderedSectionAttempts = attempt.SectionAttempts.OrderBy(sa => sa.OrderIndex).ToList();

        // Determine which section to return based on sectionIndex or currentSectionId
        SectionAttempt? currentSectionAttempt = null;
        Section? currentSection = null;
        if (sectionIndex.HasValue && sectionIndex.Value >= 0 && sectionIndex.Value < orderedSectionAttempts.Count)
        {
            currentSectionAttempt = orderedSectionAttempts[sectionIndex.Value];
            currentSection = currentSectionAttempt.Section;
        }
        else if (attempt.CurrentSectionId.HasValue)
        {
            currentSectionAttempt = orderedSectionAttempts.FirstOrDefault(sa => sa.SectionId == attempt.CurrentSectionId);
            currentSection = currentSectionAttempt?.Section;
        }

        return new AttemptDetailDto
        {
            Id = attempt.Id,
            UserTrainingId = attempt.UserTrainingId,
            TrainingTitle = training.Title,
            StartedAt = attempt.StartedAt,
            CompletedAt = attempt.CompletedAt,
            TimeSpentSeconds = attempt.TimeSpentSeconds,
            TimeLimitSeconds = timeLimitSeconds,
            RemainingSeconds = remainingSeconds,
            CurrentSectionId = currentSection?.Id ?? attempt.CurrentSectionId,
            Status = attempt.Status.ToString(),
            TotalSections = attempt.SectionAttempts.Count, // Use actual sections in this attempt (may be subset if random)
            CompletedSections = attempt.SectionAttempts.Count(sa => sa.Status == SectionAttemptStatus.Completed),
            FastForward = training.FastForward,
            CurrentSection = currentSection != null ? MapSectionDetail(currentSection, currentSectionAttempt?.SelectedQuestionIds) : null,
            SectionAttempts = orderedSectionAttempts.Select(sa => new SectionAttemptDto
            {
                Id = sa.Id,
                SectionId = sa.SectionId,
                SectionTitle = sa.Section.Title,
                OrderIndex = sa.OrderIndex, // Use attempt's order index for random sections support
                StartedAt = sa.StartedAt,
                CompletedAt = sa.CompletedAt,
                Status = sa.Status.ToString(),
                UserAnswers = sa.UserAnswers
                    .GroupBy(ua => ua.QuestionId)
                    .Select(g => new UserAnswerDto
                    {
                        QuestionId = g.Key,
                        AnswerIds = g.Select(ua => ua.AnswerId).ToList()
                    }).ToList()
            }).ToList()
        };
    }

    public async Task<ResumeAttemptDto?> ResumeAttemptAsync(Guid attemptId)
    {
        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.Training)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.Questions.OrderBy(q => q.OrderIndex))
                        .ThenInclude(q => q.Answers.OrderBy(a => a.OrderIndex))
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.SectionVideos.OrderBy(sv => sv.OrderIndex))
                        .ThenInclude(sv => sv.Video)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.SectionDocuments.OrderBy(sd => sd.OrderIndex))
                        .ThenInclude(sd => sd.Document)
            .FirstOrDefaultAsync(ta => ta.Id == attemptId && ta.Status == AttemptStatus.InProgress);

        if (attempt == null) return null;

        var training = attempt.UserTraining.Training;
        var timeLimitSeconds = training.TimeLimitMinutes * 60;
        var elapsedSeconds = (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds;
        var remainingSeconds = Math.Max(0, timeLimitSeconds - elapsedSeconds);

        // If time is up, timeout the attempt
        if (remainingSeconds <= 0)
        {
            await TimeoutAttemptAsync(attemptId);
            return null;
        }

        // Find the next section to attempt (first non-completed section)
        var nextSectionAttempt = attempt.SectionAttempts
            .OrderBy(sa => sa.OrderIndex)
            .FirstOrDefault(sa => sa.Status != SectionAttemptStatus.Completed);

        if (nextSectionAttempt == null) return null;

        // Update current section and section attempt status
        attempt.CurrentSectionId = nextSectionAttempt.SectionId;
        if (nextSectionAttempt.Status == SectionAttemptStatus.NotStarted)
        {
            nextSectionAttempt.Status = SectionAttemptStatus.InProgress;
            nextSectionAttempt.StartedAt = DateTime.UtcNow;
        }

        _unitOfWork.TrainingAttempts.Update(attempt);
        await _unitOfWork.SaveChangesAsync();

        var section = nextSectionAttempt.Section;

        return new ResumeAttemptDto
        {
            AttemptId = attempt.Id,
            RemainingSeconds = remainingSeconds,
            NextSectionId = section.Id,
            NextSectionTitle = section.Title,
            Section = MapSectionDetail(section, nextSectionAttempt.SelectedQuestionIds)
        };
    }

    public async Task<SectionAttemptDto?> StartSectionAsync(Guid attemptId, Guid sectionId)
    {
        var sectionAttempt = await _context.SectionAttempts
            .Include(sa => sa.Section)
            .FirstOrDefaultAsync(sa => sa.TrainingAttemptId == attemptId && sa.SectionId == sectionId);

        if (sectionAttempt == null) return null;

        sectionAttempt.Status = SectionAttemptStatus.InProgress;
        sectionAttempt.StartedAt = DateTime.UtcNow;

        // Update training attempt current section
        var attempt = await _unitOfWork.TrainingAttempts.GetByIdAsync(attemptId);
        if (attempt != null)
        {
            attempt.CurrentSectionId = sectionId;
            _unitOfWork.TrainingAttempts.Update(attempt);
        }

        await _unitOfWork.SaveChangesAsync();

        return new SectionAttemptDto
        {
            Id = sectionAttempt.Id,
            SectionId = sectionAttempt.SectionId,
            SectionTitle = sectionAttempt.Section.Title,
            OrderIndex = sectionAttempt.OrderIndex,
            StartedAt = sectionAttempt.StartedAt,
            Status = sectionAttempt.Status.ToString()
        };
    }

    public async Task<bool> SubmitSectionAsync(SubmitSectionDto dto)
    {
        var sectionAttempt = await _context.SectionAttempts
            .Include(sa => sa.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.Training)
                        .ThenInclude(t => t.Sections.OrderBy(s => s.OrderIndex))
            .Include(sa => sa.TrainingAttempt)
                .ThenInclude(ta => ta.SectionAttempts)
            .FirstOrDefaultAsync(sa => sa.Id == dto.SectionAttemptId);

        if (sectionAttempt == null) return false;

        // Save user answers
        foreach (var answer in dto.Answers)
        {
            foreach (var answerId in answer.AnswerIds)
            {
                var userAnswer = new UserAnswer
                {
                    SectionAttemptId = sectionAttempt.Id,
                    QuestionId = answer.QuestionId,
                    AnswerId = answerId
                };
                await _context.UserAnswers.AddAsync(userAnswer);
            }
        }

        // Mark section as completed
        sectionAttempt.Status = SectionAttemptStatus.Completed;
        sectionAttempt.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Check if all sections are completed
        var attempt = sectionAttempt.TrainingAttempt;
        var sectionStatuses = attempt.SectionAttempts.Select(sa => $"{sa.Id}: {sa.Status}").ToList();
        Console.WriteLine($"Section statuses: {string.Join(", ", sectionStatuses)}");
        Console.WriteLine($"Current section ID: {sectionAttempt.Id}");

        var allSectionsCompleted = attempt.SectionAttempts.All(sa =>
            sa.Id == sectionAttempt.Id || sa.Status == SectionAttemptStatus.Completed);

        Console.WriteLine($"allSectionsCompleted: {allSectionsCompleted}");

        if (allSectionsCompleted)
        {
            Console.WriteLine("All sections completed - calling CompleteAttemptAsync");
            await CompleteAttemptAsync(attempt.Id);
            Console.WriteLine("CompleteAttemptAsync finished");
        }
        else
        {
            // Move to next section - use attempt's section order for random sections support
            var orderedSectionAttempts = attempt.SectionAttempts.OrderBy(sa => sa.OrderIndex).ToList();
            var currentIndex = orderedSectionAttempts.FindIndex(sa => sa.Id == sectionAttempt.Id);
            if (currentIndex < orderedSectionAttempts.Count - 1)
            {
                var nextSectionAttempt = orderedSectionAttempts[currentIndex + 1];
                attempt.CurrentSectionId = nextSectionAttempt.SectionId;

                nextSectionAttempt.Status = SectionAttemptStatus.InProgress;
                nextSectionAttempt.StartedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
            }
        }

        return true;
    }

    public async Task<TrainingResultDto?> TimeoutAttemptAsync(Guid attemptId)
    {
        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.Training)
            .FirstOrDefaultAsync(ta => ta.Id == attemptId);

        if (attempt == null) return null;

        attempt.Status = AttemptStatus.TimedOut;
        attempt.CompletedAt = DateTime.UtcNow;
        attempt.TimeSpentSeconds = attempt.UserTraining.Training.TimeLimitMinutes * 60;

        await _context.SaveChangesAsync();

        return await CalculateAndSaveResultAsync(attemptId);
    }

    public async Task<TrainingAttemptDto?> GetInProgressAttemptAsync(Guid userId, Guid trainingId)
    {
        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
            .FirstOrDefaultAsync(ta =>
                ta.UserTraining.UserId == userId &&
                ta.UserTraining.TrainingId == trainingId &&
                ta.Status == AttemptStatus.InProgress);

        if (attempt == null) return null;

        return await GetAttemptDtoAsync(attempt.Id);
    }

    public async Task<IEnumerable<TrainingAttemptDto>> GetUserAttemptsAsync(Guid userId)
    {
        var attempts = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.Training)
                    .ThenInclude(t => t.Sections)
            .Include(ta => ta.SectionAttempts)
            .Where(ta => ta.UserTraining.UserId == userId)
            .ToListAsync();

        return attempts.Select(attempt =>
        {
            var training = attempt.UserTraining.Training;
            var timeLimitSeconds = training.TimeLimitMinutes * 60;
            var elapsedSeconds = attempt.CompletedAt.HasValue
                ? (int)(attempt.CompletedAt.Value - attempt.StartedAt).TotalSeconds
                : (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds;
            var remainingSeconds = Math.Max(0, timeLimitSeconds - elapsedSeconds);

            return new TrainingAttemptDto
            {
                Id = attempt.Id,
                UserTrainingId = attempt.UserTrainingId,
                TrainingTitle = training.Title,
                StartedAt = attempt.StartedAt,
                CompletedAt = attempt.CompletedAt,
                TimeSpentSeconds = attempt.TimeSpentSeconds,
                TimeLimitSeconds = timeLimitSeconds,
                RemainingSeconds = remainingSeconds,
                CurrentSectionId = attempt.CurrentSectionId,
                Status = attempt.Status.ToString(),
                TotalSections = training.Sections.Count,
                CompletedSections = attempt.SectionAttempts.Count(sa => sa.Status == SectionAttemptStatus.Completed),
                FastForward = training.FastForward
            };
        });
    }

    private async Task<TrainingAttemptDto?> GetAttemptDtoAsync(Guid attemptId)
    {
        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.Training)
                    .ThenInclude(t => t.Sections)
            .Include(ta => ta.SectionAttempts)
            .FirstOrDefaultAsync(ta => ta.Id == attemptId);

        if (attempt == null) return null;

        var training = attempt.UserTraining.Training;
        var timeLimitSeconds = training.TimeLimitMinutes * 60;
        var elapsedSeconds = (int)(DateTime.UtcNow - attempt.StartedAt).TotalSeconds;
        var remainingSeconds = Math.Max(0, timeLimitSeconds - elapsedSeconds);

        return new TrainingAttemptDto
        {
            Id = attempt.Id,
            UserTrainingId = attempt.UserTrainingId,
            TrainingTitle = training.Title,
            StartedAt = attempt.StartedAt,
            CompletedAt = attempt.CompletedAt,
            TimeSpentSeconds = attempt.TimeSpentSeconds,
            TimeLimitSeconds = timeLimitSeconds,
            RemainingSeconds = remainingSeconds,
            CurrentSectionId = attempt.CurrentSectionId,
            Status = attempt.Status.ToString(),
            TotalSections = training.Sections.Count,
            CompletedSections = attempt.SectionAttempts.Count(sa => sa.Status == SectionAttemptStatus.Completed),
            FastForward = training.FastForward
        };
    }

    private async Task CompleteAttemptAsync(Guid attemptId)
    {
        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
            .FirstOrDefaultAsync(ta => ta.Id == attemptId);
        if (attempt == null) return;

        attempt.Status = AttemptStatus.Completed;
        attempt.CompletedAt = DateTime.UtcNow;
        attempt.TimeSpentSeconds = (int)(attempt.CompletedAt.Value - attempt.StartedAt).TotalSeconds;

        await _context.SaveChangesAsync();

        // Calculate and save result
        await CalculateAndSaveResultAsync(attemptId);
    }

    private async Task<TrainingResultDto?> CalculateAndSaveResultAsync(Guid attemptId)
    {
        Console.WriteLine($"CalculateAndSaveResultAsync called for attemptId: {attemptId}");

        var attempt = await _context.TrainingAttempts
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.User)
            .Include(ta => ta.UserTraining)
                .ThenInclude(ut => ut.Training)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.UserAnswers)
                    .ThenInclude(ua => ua.Answer)
            .Include(ta => ta.SectionAttempts)
                .ThenInclude(sa => sa.Section)
                    .ThenInclude(s => s.Questions)
                        .ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(ta => ta.Id == attemptId);

        if (attempt == null) return null;

        // Get only the questions that were actually loaded for this attempt
        // If SelectedQuestionIds is set, use only those questions; otherwise use all parent questions
        // Only include scoring questions (IsScoring == true) in the calculation
        var allQuestions = new List<Question>();
        foreach (var sectionAttempt in attempt.SectionAttempts)
        {
            var parentQuestions = sectionAttempt.Section.Questions
                .Where(q => q.ParentQuestionId == null && q.IsScoring)
                .ToList();

            if (!string.IsNullOrEmpty(sectionAttempt.SelectedQuestionIds))
            {
                // Random questions were selected - only count those that are scoring
                var selectedIds = sectionAttempt.SelectedQuestionIds
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => Guid.Parse(id.Trim()))
                    .ToHashSet();

                allQuestions.AddRange(parentQuestions.Where(q => selectedIds.Contains(q.Id)));
            }
            else
            {
                // No random selection - include all parent scoring questions
                allQuestions.AddRange(parentQuestions);
            }
        }

        var totalQuestions = allQuestions.Count;
        var correctAnswers = 0;

        foreach (var question in allQuestions)
        {
            var userAnswers = attempt.SectionAttempts
                .SelectMany(sa => sa.UserAnswers)
                .Where(ua => ua.QuestionId == question.Id)
                .ToList();

            var isCorrect = CheckAnswer(question, userAnswers);
            if (isCorrect) correctAnswers++;
        }

        var score = totalQuestions > 0 ? (decimal)correctAnswers / totalQuestions * 100 : 0;
        var isPassed = score >= attempt.UserTraining.Training.PassingScore;

        // Update UserTraining status based on pass/fail
        if (attempt.UserTraining != null)
        {
            attempt.UserTraining.Status = isPassed ? AssignmentStatus.Passed : AssignmentStatus.Failed;
        }

        var result = new TrainingResult
        {
            TrainingAttemptId = attemptId,
            TotalQuestions = totalQuestions,
            CorrectAnswers = correctAnswers,
            Score = score,
            IsPassed = isPassed,
            CompletedAt = attempt.CompletedAt ?? DateTime.UtcNow
        };

        await _context.TrainingResults.AddAsync(result);
        await _context.SaveChangesAsync();

        Console.WriteLine($"TrainingResult saved with Id: {result.Id}, Score: {result.Score}, IsPassed: {result.IsPassed}");

        return new TrainingResultDto
        {
            Id = result.Id,
            TrainingAttemptId = result.TrainingAttemptId,
            TrainingTitle = attempt.UserTraining.Training.Title,
            UserName = attempt.UserTraining.User.FullName,
            TotalQuestions = result.TotalQuestions,
            CorrectAnswers = result.CorrectAnswers,
            Score = result.Score,
            PassingScore = attempt.UserTraining.Training.PassingScore,
            IsPassed = result.IsPassed,
            CompletedAt = result.CompletedAt,
            TimeSpentSeconds = attempt.TimeSpentSeconds
        };
    }

    private bool CheckAnswer(Question question, List<UserAnswer> userAnswers)
    {
        var correctAnswerIds = question.Answers
            .Where(a => a.IsCorrect)
            .Select(a => a.Id)
            .ToHashSet();

        var userAnswerIds = userAnswers.Select(ua => ua.AnswerId).ToHashSet();

        return correctAnswerIds.SetEquals(userAnswerIds);
    }

    private QuestionDto MapQuestion(Question q, List<Question> allQuestions)
    {
        // Find child questions for this question from all questions
        var childQuestions = allQuestions
            .Where(cq => cq.ParentQuestionId == q.Id)
            .OrderBy(cq => cq.OrderIndex)
            .ToList();

        return new QuestionDto
        {
            Id = q.Id,
            SectionId = q.SectionId,
            QuestionText = q.QuestionText,
            QuestionType = q.QuestionType.ToString(),
            ParentQuestionId = q.ParentQuestionId,
            ParentAnswerId = q.ParentAnswerId,
            OrderIndex = q.OrderIndex,
            Answers = q.Answers.OrderBy(a => a.OrderIndex).Select(a => new AnswerDto
            {
                Id = a.Id,
                QuestionId = a.QuestionId,
                AnswerText = a.AnswerText,
                IsCorrect = false, // Don't expose correct answers during attempt
                OrderIndex = a.OrderIndex
            }).ToList(),
            ChildQuestions = childQuestions.Select(cq => MapQuestion(cq, allQuestions)).ToList()
        };
    }

    private SectionDetailDto MapSectionDetail(Section section, string? selectedQuestionIds = null)
    {
        // Get all questions as a list to build parent-child relationships
        var allQuestions = section.Questions.ToList();

        // Get only parent questions (those without a parent)
        var parentQuestions = allQuestions
            .Where(q => q.ParentQuestionId == null)
            .OrderBy(q => q.OrderIndex)
            .ToList();

        // Apply random question selection if specified
        if (!string.IsNullOrEmpty(selectedQuestionIds))
        {
            var selectedIds = selectedQuestionIds.Split(',')
                .Select(id => Guid.TryParse(id.Trim(), out var guid) ? guid : Guid.Empty)
                .Where(id => id != Guid.Empty)
                .ToHashSet();

            // Filter and order parent questions by their position in selectedQuestionIds
            var selectedIdsList = selectedQuestionIds.Split(',')
                .Select(id => Guid.TryParse(id.Trim(), out var guid) ? guid : Guid.Empty)
                .Where(id => id != Guid.Empty)
                .ToList();

            parentQuestions = parentQuestions
                .Where(q => selectedIds.Contains(q.Id))
                .OrderBy(q => selectedIdsList.IndexOf(q.Id))
                .ToList();
        }

        return new SectionDetailDto
        {
            Id = section.Id,
            TrainingId = section.TrainingId,
            Title = section.Title,
            Description = section.Description,
            OrderIndex = section.OrderIndex,
            QuestionCount = parentQuestions.Count,
            Questions = parentQuestions.Select(q => MapQuestion(q, allQuestions)).ToList(),
            Videos = section.SectionVideos?.OrderBy(sv => sv.OrderIndex).Select(sv => new SectionVideoDto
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
                    FolderId = sv.Video.FolderId,
                    OrganizationId = sv.Video.OrganizationId,
                    TrainingId = sv.Video.TrainingId,
                    SectionId = sv.Video.SectionId,
                    SourceVideoId = sv.Video.SourceVideoId,
                    CreatedAt = sv.Video.CreatedAt
                }
            }).ToList() ?? new List<SectionVideoDto>(),
            Documents = section.SectionDocuments?.OrderBy(sd => sd.OrderIndex).Select(sd => new SectionDocumentDto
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
                    FolderId = sd.Document.FolderId,
                    OrganizationId = sd.Document.OrganizationId,
                    TrainingId = sd.Document.TrainingId,
                    SectionId = sd.Document.SectionId,
                    SourceDocumentId = sd.Document.SourceDocumentId,
                    CreatedAt = sd.Document.CreatedAt
                }
            }).ToList() ?? new List<SectionDocumentDto>()
        };
    }
}
