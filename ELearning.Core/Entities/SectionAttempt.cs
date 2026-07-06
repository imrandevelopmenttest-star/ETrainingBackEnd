using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class SectionAttempt : BaseEntity
{
    public Guid TrainingAttemptId { get; set; }
    public Guid SectionId { get; set; }
    public int OrderIndex { get; set; } // Order in this specific attempt (supports random sections)
    public string? SelectedQuestionIds { get; set; } // Comma-separated question IDs for random questions
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public SectionAttemptStatus Status { get; set; } = SectionAttemptStatus.NotStarted;

    // Navigation properties
    public virtual TrainingAttempt TrainingAttempt { get; set; } = null!;
    public virtual Section Section { get; set; } = null!;
    public virtual ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
}
