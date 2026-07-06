using ELearning.Application.DTOs.Training;

namespace ELearning.Application.DTOs.Attempt;

public class StartAttemptDto
{
    public Guid UserTrainingId { get; set; }
}

public class TrainingAttemptDto
{
    public Guid Id { get; set; }
    public Guid UserTrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int TimeSpentSeconds { get; set; }
    public int TimeLimitSeconds { get; set; }
    public int RemainingSeconds { get; set; }
    public Guid? CurrentSectionId { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalSections { get; set; }
    public int CompletedSections { get; set; }
    public bool FastForward { get; set; } = true;
}

public class AttemptDetailDto : TrainingAttemptDto
{
    public SectionDetailDto? CurrentSection { get; set; }
    public List<SectionAttemptDto> SectionAttempts { get; set; } = new();
}

public class SectionAttemptDto
{
    public Guid Id { get; set; }
    public Guid SectionId { get; set; }
    public string SectionTitle { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<UserAnswerDto> UserAnswers { get; set; } = new();
}

public class UserAnswerDto
{
    public Guid QuestionId { get; set; }
    public List<Guid> AnswerIds { get; set; } = new();
}

public class SubmitSectionDto
{
    public Guid SectionAttemptId { get; set; }
    public List<SubmitAnswerDto> Answers { get; set; } = new();
}

public class SubmitAnswerDto
{
    public Guid QuestionId { get; set; }
    public List<Guid> AnswerIds { get; set; } = new();
}

public class ResumeAttemptDto
{
    public Guid AttemptId { get; set; }
    public int RemainingSeconds { get; set; }
    public Guid NextSectionId { get; set; }
    public string NextSectionTitle { get; set; } = string.Empty;
    public SectionDetailDto Section { get; set; } = null!;
}
