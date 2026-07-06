using System.Security.Claims;
using ELearning.Application.DTOs.Document;
using ELearning.Application.DTOs.Result;
using ELearning.Application.DTOs.Training;
using ELearning.Application.DTOs.Video;
using ELearning.Application.Services;
using ELearning.Core.Entities;
using ELearning.Core.Interfaces;
using ELearning.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ELearning.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ResultsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICertificateTemplateService _certificateService;
    private readonly IPdfService _pdfService;

    public ResultsController(AppDbContext context, ICertificateTemplateService certificateService, IPdfService pdfService)
    {
        _context = context;
        _certificateService = certificateService;
        _pdfService = pdfService;
    }

    [HttpGet("user-training/{userTrainingId}")]
    public async Task<IActionResult> GetResultByUserTrainingId(Guid userTrainingId)
    {
        // Find the latest completed attempt for this user training
        var latestAttempt = await _context.TrainingAttempts
            .Where(ta => ta.UserTrainingId == userTrainingId && ta.Status == Core.Enums.AttemptStatus.Completed)
            .OrderByDescending(ta => ta.CompletedAt)
            .FirstOrDefaultAsync();

        if (latestAttempt == null)
            return NotFound("No completed attempt found for this training");

        return await GetResultByAttemptId(latestAttempt.Id);
    }

    [HttpGet("attempt/{attemptId}")]
    public async Task<IActionResult> GetResultByAttemptId(Guid attemptId)
    {
        // Use AsSplitQuery to avoid cartesian explosion and AsNoTracking for read-only data
        var result = await _context.TrainingResults
            .AsNoTracking()
            .AsSplitQuery()
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.Training)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.User)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.SectionAttempts)
                    .ThenInclude(sa => sa.UserAnswers)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.SectionAttempts)
                    .ThenInclude(sa => sa.Section)
                        .ThenInclude(s => s.Questions.Where(q => q.ParentQuestionId == null))
                            .ThenInclude(q => q.Answers)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.SectionAttempts)
                    .ThenInclude(sa => sa.Section)
                        .ThenInclude(s => s.SectionVideos)
                            .ThenInclude(sv => sv.Video)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.SectionAttempts)
                    .ThenInclude(sa => sa.Section)
                        .ThenInclude(s => s.SectionDocuments)
                            .ThenInclude(sd => sd.Document)
            .FirstOrDefaultAsync(r => r.TrainingAttemptId == attemptId);

        if (result == null)
            return NotFound();

        // Get all sections with videos, documents, and questions
        var sectionReviews = new List<SectionReviewDto>();
        var allQuestionReviews = new List<QuestionReviewDto>();
        var questionOrderIndex = 1;

        // Order sections by attempt's OrderIndex (supports random sections)
        foreach (var sectionAttempt in result.TrainingAttempt.SectionAttempts.OrderBy(sa => sa.OrderIndex))
        {
            var section = sectionAttempt.Section;
            var userAnswersByQuestion = sectionAttempt.UserAnswers
                .GroupBy(ua => ua.QuestionId)
                .ToDictionary(g => g.Key, g => g.Select(ua => ua.AnswerId).ToList());

            var sectionQuestions = new List<QuestionReviewDto>();

            // Get questions - filter by SelectedQuestionIds if random questions were used
            // Only include scoring questions (IsScoring == true) in the review
            var parentQuestions = section.Questions.Where(q => q.ParentQuestionId == null && q.IsScoring).ToList();
            IEnumerable<Question> questionsToShow;

            if (!string.IsNullOrEmpty(sectionAttempt.SelectedQuestionIds))
            {
                // Random questions were selected - show only those in the stored order
                var selectedIdsList = sectionAttempt.SelectedQuestionIds
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(id => Guid.Parse(id.Trim()))
                    .ToList();

                // Order by the position in SelectedQuestionIds to preserve random order
                questionsToShow = selectedIdsList
                    .Select(id => parentQuestions.FirstOrDefault(q => q.Id == id))
                    .Where(q => q != null)!;
            }
            else
            {
                // No random selection - show all scoring questions in original order
                questionsToShow = parentQuestions.OrderBy(q => q.OrderIndex);
            }

            foreach (var question in questionsToShow)
            {
                var selectedAnswerIds = userAnswersByQuestion.GetValueOrDefault(question.Id, new List<Guid>());
                var correctAnswerIds = question.Answers.Where(a => a.IsCorrect).Select(a => a.Id).ToList();

                // Check if user got this question correct
                var isQuestionCorrect = question.QuestionType.ToString() == "MultipleChoice"
                    ? selectedAnswerIds.OrderBy(x => x).SequenceEqual(correctAnswerIds.OrderBy(x => x))
                    : selectedAnswerIds.Any() && correctAnswerIds.Contains(selectedAnswerIds.First());

                var questionReview = new QuestionReviewDto
                {
                    Id = question.Id,
                    QuestionText = question.QuestionText,
                    QuestionType = question.QuestionType.ToString(),
                    OrderIndex = questionOrderIndex++,
                    IsCorrect = isQuestionCorrect,
                    Answers = question.Answers.OrderBy(a => a.OrderIndex).Select(a => new AnswerReviewDto
                    {
                        Id = a.Id,
                        AnswerText = a.AnswerText,
                        IsCorrect = a.IsCorrect,
                        IsSelected = selectedAnswerIds.Contains(a.Id),
                        OrderIndex = a.OrderIndex
                    }).ToList()
                };

                sectionQuestions.Add(questionReview);
                allQuestionReviews.Add(questionReview);
            }

            sectionReviews.Add(new SectionReviewDto
            {
                Id = section.Id,
                Title = section.Title,
                OrderIndex = section.OrderIndex,
                Videos = section.SectionVideos?.OrderBy(sv => sv.OrderIndex).Select(sv => new SectionVideoDto
                {
                    Id = sv.Id,
                    OrderIndex = sv.OrderIndex,
                    Video = new VideoDto
                    {
                        Id = sv.Video.Id,
                        Title = sv.Video.Title,
                        Description = sv.Video.Description,
                        FilePath = sv.Video.FilePath,
                        ThumbnailPath = sv.Video.ThumbnailPath,
                        DurationSeconds = sv.Video.DurationSeconds,
                        ContentType = sv.Video.ContentType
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
                        FilePath = sd.Document.FilePath,
                        ContentType = sd.Document.ContentType,
                        FileSize = sd.Document.FileSize,
                        PageCount = sd.Document.PageCount
                    }
                }).ToList() ?? new List<SectionDocumentDto>(),
                Questions = sectionQuestions
            });
        }

        return Ok(new TrainingResultDto
        {
            Id = result.Id,
            TrainingAttemptId = result.TrainingAttemptId,
            UserTrainingId = result.TrainingAttempt.UserTrainingId,
            TrainingCode = result.TrainingAttempt.UserTraining.Training.Code,
            TrainingTitle = result.TrainingAttempt.UserTraining.Training.Title,
            UserName = result.TrainingAttempt.UserTraining.User.FullName,
            TotalQuestions = result.TotalQuestions,
            CorrectAnswers = result.CorrectAnswers,
            Score = result.Score,
            PassingScore = result.TrainingAttempt.UserTraining.Training.PassingScore,
            IsPassed = result.IsPassed,
            CompletedAt = result.CompletedAt,
            TimeSpentSeconds = result.TrainingAttempt.TimeSpentSeconds,
            Sections = sectionReviews,
            Questions = allQuestionReviews,
            ShowResult = result.TrainingAttempt.UserTraining.Training.ShowResult,
            ShowCertificate = result.TrainingAttempt.UserTraining.Training.ShowCertificate
        });
    }

    [HttpGet("user/{userId}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetUserResults(Guid userId)
    {
        var results = await _context.TrainingResults
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.Training)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.User)
            .Where(r => r.TrainingAttempt.UserTraining.UserId == userId)
            .ToListAsync();

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound();

        var totalAssigned = await _context.UserTrainings.CountAsync(ut => ut.UserId == userId);

        return Ok(new UserResultSummaryDto
        {
            UserId = userId,
            UserName = user.FullName,
            TotalTrainingsAssigned = totalAssigned,
            TotalTrainingsCompleted = results.Count,
            TotalTrainingsPassed = results.Count(r => r.IsPassed),
            AverageScore = results.Any() ? results.Average(r => r.Score) : 0,
            Results = results.Select(r => new TrainingResultDto
            {
                Id = r.Id,
                TrainingAttemptId = r.TrainingAttemptId,
                UserTrainingId = r.TrainingAttempt.UserTrainingId,
                TrainingCode = r.TrainingAttempt.UserTraining.Training.Code,
                TrainingTitle = r.TrainingAttempt.UserTraining.Training.Title,
                UserName = r.TrainingAttempt.UserTraining.User.FullName,
                TotalQuestions = r.TotalQuestions,
                CorrectAnswers = r.CorrectAnswers,
                Score = r.Score,
                PassingScore = r.TrainingAttempt.UserTraining.Training.PassingScore,
                IsPassed = r.IsPassed,
                CompletedAt = r.CompletedAt,
                TimeSpentSeconds = r.TrainingAttempt.TimeSpentSeconds
            }).ToList()
        });
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyResults()
    {
        var userId = GetCurrentUserId();

        // Use projection for better performance
        var results = await _context.TrainingResults
            .AsNoTracking()
            .Where(r => r.TrainingAttempt.UserTraining.UserId == userId)
            .Select(r => new
            {
                r.Id,
                r.TrainingAttemptId,
                UserTrainingId = r.TrainingAttempt.UserTrainingId,
                TrainingId = r.TrainingAttempt.UserTraining.TrainingId,
                TrainingCode = r.TrainingAttempt.UserTraining.Training.Code,
                TrainingTitle = r.TrainingAttempt.UserTraining.Training.Title,
                r.TotalQuestions,
                r.CorrectAnswers,
                r.Score,
                PassingScore = r.TrainingAttempt.UserTraining.Training.PassingScore,
                r.IsPassed,
                r.CompletedAt,
                r.TrainingAttempt.TimeSpentSeconds,
                AttemptsAllowed = r.TrainingAttempt.UserTraining.Training.AttemptsAllowed
            })
            .ToListAsync();

        // Get attempt counts per user training
        var userTrainingIds = results.Select(r => r.UserTrainingId).Distinct().ToList();
        var attemptCounts = await _context.TrainingAttempts
            .AsNoTracking()
            .Where(ta => userTrainingIds.Contains(ta.UserTrainingId) && ta.Status == Core.Enums.AttemptStatus.Completed)
            .GroupBy(ta => ta.UserTrainingId)
            .Select(g => new { UserTrainingId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.UserTrainingId, x => x.Count);

        return Ok(results.Select(r => {
            var attemptsTaken = attemptCounts.GetValueOrDefault(r.UserTrainingId, 0);
            var canRetry = r.AttemptsAllowed == 0 || attemptsTaken < r.AttemptsAllowed;

            return new TrainingResultDto
            {
                Id = r.Id,
                TrainingAttemptId = r.TrainingAttemptId,
                UserTrainingId = r.UserTrainingId,
                TrainingId = r.TrainingId,
                TrainingCode = r.TrainingCode,
                TrainingTitle = r.TrainingTitle,
                UserName = "",
                TotalQuestions = r.TotalQuestions,
                CorrectAnswers = r.CorrectAnswers,
                Score = r.Score,
                PassingScore = r.PassingScore,
                IsPassed = r.IsPassed,
                CompletedAt = r.CompletedAt,
                TimeSpentSeconds = r.TimeSpentSeconds,
                AttemptsAllowed = r.AttemptsAllowed,
                AttemptsTaken = attemptsTaken,
                CanRetry = canRetry
            };
        }));
    }

    [HttpGet("checklist/{userChecklistId}")]
    public async Task<IActionResult> GetChecklistResults(Guid userChecklistId)
    {
        var userChecklist = await _context.UserChecklists
            .Include(uc => uc.User)
            .Include(uc => uc.Checklist)
            .Include(uc => uc.UserTrainings)
                .ThenInclude(ut => ut.TrainingAttempts)
                    .ThenInclude(ta => ta.TrainingResult)
            .Include(uc => uc.UserTrainings)
                .ThenInclude(ut => ut.Training)
            .FirstOrDefaultAsync(uc => uc.Id == userChecklistId);

        if (userChecklist == null)
            return NotFound();

        var trainingResults = userChecklist.UserTrainings
            .SelectMany(ut => ut.TrainingAttempts)
            .Where(ta => ta.TrainingResult != null)
            .Select(ta => new TrainingResultDto
            {
                Id = ta.TrainingResult!.Id,
                TrainingAttemptId = ta.Id,
                UserTrainingId = ta.UserTrainingId,
                TrainingCode = ta.UserTraining.Training.Code,
                TrainingTitle = ta.UserTraining.Training.Title,
                UserName = userChecklist.User.FullName,
                TotalQuestions = ta.TrainingResult.TotalQuestions,
                CorrectAnswers = ta.TrainingResult.CorrectAnswers,
                Score = ta.TrainingResult.Score,
                PassingScore = ta.UserTraining.Training.PassingScore,
                IsPassed = ta.TrainingResult.IsPassed,
                CompletedAt = ta.TrainingResult.CompletedAt,
                TimeSpentSeconds = ta.TimeSpentSeconds
            }).ToList();

        var totalTrainings = userChecklist.UserTrainings.Count;
        var completedTrainings = trainingResults.Count;
        var passedTrainings = trainingResults.Count(r => r.IsPassed);

        return Ok(new ChecklistResultDto
        {
            UserChecklistId = userChecklistId,
            ChecklistTitle = userChecklist.Checklist.Title,
            UserName = userChecklist.User.FullName,
            TotalTrainings = totalTrainings,
            CompletedTrainings = completedTrainings,
            PassedTrainings = passedTrainings,
            OverallScore = trainingResults.Any() ? trainingResults.Average(r => r.Score) : 0,
            IsCompleted = completedTrainings == totalTrainings,
            TrainingResults = trainingResults
        });
    }

    [HttpGet("attempt/{attemptId}/certificate")]
    public async Task<IActionResult> GetCertificate(Guid attemptId)
    {
        var result = await _context.TrainingResults
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.Training)
                        .ThenInclude(t => t.Organization)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.User)
            .FirstOrDefaultAsync(r => r.TrainingAttemptId == attemptId);

        if (result == null)
            return NotFound("Result not found");

        var training = result.TrainingAttempt.UserTraining.Training;
        var user = result.TrainingAttempt.UserTraining.User;
        var organizationId = training.OrganizationId;

        // Determine certificate type based on pass/fail
        var certificateType = result.IsPassed ? CertificateTypes.Pass : CertificateTypes.Fail;

        // Get the effective certificate template for this organization
        var template = await _certificateService.GetEffectiveTemplateAsync(certificateType, organizationId);

        if (template == null)
            return NotFound($"No {certificateType.ToLower()} certificate template found");

        // Replace placeholders in the HTML template
        var certificateHtml = ReplacePlaceholders(template.HtmlContent, new CertificatePlaceholders
        {
            UserName = user.FullName,
            TrainingTitle = training.Title,
            Score = result.Score,
            PassingScore = training.PassingScore,
            CompletedAt = result.CompletedAt,
            OrganizationName = training.Organization?.Name ?? "Organization",
            IsPassed = result.IsPassed,
            TotalQuestions = result.TotalQuestions,
            CorrectAnswers = result.CorrectAnswers
        });

        return Ok(new CertificateResponseDto
        {
            Html = certificateHtml,
            Type = certificateType,
            UserName = user.FullName,
            TrainingTitle = training.Title,
            CompletedAt = result.CompletedAt
        });
    }

    [HttpGet("attempt/{attemptId}/certificate/download")]
    public async Task<IActionResult> DownloadCertificatePdf(Guid attemptId)
    {
        var result = await _context.TrainingResults
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.Training)
                        .ThenInclude(t => t.Organization)
            .Include(r => r.TrainingAttempt)
                .ThenInclude(ta => ta.UserTraining)
                    .ThenInclude(ut => ut.User)
            .FirstOrDefaultAsync(r => r.TrainingAttemptId == attemptId);

        if (result == null)
            return NotFound("Result not found");

        var training = result.TrainingAttempt.UserTraining.Training;
        var user = result.TrainingAttempt.UserTraining.User;
        var organizationId = training.OrganizationId;

        // Determine certificate type based on pass/fail
        var certificateType = result.IsPassed ? CertificateTypes.Pass : CertificateTypes.Fail;

        // Get the effective certificate template for this organization
        var template = await _certificateService.GetEffectiveTemplateAsync(certificateType, organizationId);

        if (template == null)
            return NotFound($"No {certificateType.ToLower()} certificate template found");

        // Replace placeholders in the HTML template
        var certificateHtml = ReplacePlaceholders(template.HtmlContent, new CertificatePlaceholders
        {
            UserName = user.FullName,
            TrainingTitle = training.Title,
            Score = result.Score,
            PassingScore = training.PassingScore,
            CompletedAt = result.CompletedAt,
            OrganizationName = training.Organization?.Name ?? "Organization",
            IsPassed = result.IsPassed,
            TotalQuestions = result.TotalQuestions,
            CorrectAnswers = result.CorrectAnswers
        });

        // Generate PDF from HTML
        var pdfBytes = await _pdfService.GeneratePdfFromHtmlAsync(certificateHtml, landscape: true);

        // Create safe filename
        var safeFileName = $"Certificate-{training.Title.Replace(" ", "_")}-{user.FullName.Replace(" ", "_")}.pdf";
        safeFileName = string.Concat(safeFileName.Split(Path.GetInvalidFileNameChars()));

        return File(pdfBytes, "application/pdf", safeFileName);
    }

    private string ReplacePlaceholders(string htmlContent, CertificatePlaceholders placeholders)
    {
        return htmlContent
            .Replace("{{UserName}}", placeholders.UserName)
            .Replace("{{TrainingName}}", placeholders.TrainingTitle)
            .Replace("{{TrainingTitle}}", placeholders.TrainingTitle)
            .Replace("{{Score}}", placeholders.Score.ToString("F1"))
            .Replace("{{PassingScore}}", placeholders.PassingScore.ToString())
            .Replace("{{CompletionDate}}", placeholders.CompletedAt.ToString("MMMM dd, yyyy"))
            .Replace("{{CompletedAt}}", placeholders.CompletedAt.ToString("MMMM dd, yyyy"))
            .Replace("{{CompletedDate}}", placeholders.CompletedAt.ToString("MMMM dd, yyyy"))
            .Replace("{{OrganizationName}}", placeholders.OrganizationName)
            .Replace("{{Status}}", placeholders.IsPassed ? "Passed" : "Failed")
            .Replace("{{TotalQuestions}}", placeholders.TotalQuestions.ToString())
            .Replace("{{CorrectAnswers}}", placeholders.CorrectAnswers.ToString());
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.Parse(userIdClaim!);
    }
}

public class CertificatePlaceholders
{
    public string UserName { get; set; } = string.Empty;
    public string TrainingTitle { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public decimal PassingScore { get; set; }
    public DateTime CompletedAt { get; set; }
    public string OrganizationName { get; set; } = string.Empty;
    public bool IsPassed { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectAnswers { get; set; }
}

public class CertificateResponseDto
{
    public string Html { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string TrainingTitle { get; set; } = string.Empty;
    public DateTime CompletedAt { get; set; }
}
