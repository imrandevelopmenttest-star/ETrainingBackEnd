using ELearning.Application.DTOs.Video;
using ELearning.Application.DTOs.Document;
using ELearning.Application.DTOs.Training;

namespace ELearning.Application.DTOs.Result;

public class TrainingResultDto
{
    public Guid Id { get; set; }
    public Guid TrainingAttemptId { get; set; }
    public Guid UserTrainingId { get; set; }
    public Guid TrainingId { get; set; }
    public string TrainingCode { get; set; } = string.Empty;
    public string TrainingTitle { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int TotalQuestions { get; set; }
    public int CorrectAnswers { get; set; }
    public decimal Score { get; set; }
    public decimal PassingScore { get; set; }
    public bool IsPassed { get; set; }
    public DateTime CompletedAt { get; set; }
    public int TimeSpentSeconds { get; set; }
    public List<SectionReviewDto> Sections { get; set; } = new();
    public List<QuestionReviewDto> Questions { get; set; } = new();
    public int AttemptsAllowed { get; set; } // 0 = unlimited
    public int AttemptsTaken { get; set; }
    public bool CanRetry { get; set; }
    public bool ShowResult { get; set; } = true;
    public bool ShowCertificate { get; set; } = true;
}

public class SectionReviewDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public List<SectionVideoDto> Videos { get; set; } = new();
    public List<SectionDocumentDto> Documents { get; set; } = new();
    public List<QuestionReviewDto> Questions { get; set; } = new();
}

public class QuestionReviewDto
{
    public Guid Id { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionType { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public bool IsCorrect { get; set; }
    public List<AnswerReviewDto> Answers { get; set; } = new();
}

public class AnswerReviewDto
{
    public Guid Id { get; set; }
    public string AnswerText { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public bool IsSelected { get; set; }
    public int OrderIndex { get; set; }
}

public class UserResultSummaryDto
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public int TotalTrainingsAssigned { get; set; }
    public int TotalTrainingsCompleted { get; set; }
    public int TotalTrainingsPassed { get; set; }
    public decimal AverageScore { get; set; }
    public List<TrainingResultDto> Results { get; set; } = new();
}

public class ChecklistResultDto
{
    public Guid UserChecklistId { get; set; }
    public string ChecklistTitle { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public int TotalTrainings { get; set; }
    public int CompletedTrainings { get; set; }
    public int PassedTrainings { get; set; }
    public decimal OverallScore { get; set; }
    public bool IsCompleted { get; set; }
    public List<TrainingResultDto> TrainingResults { get; set; } = new();
}
