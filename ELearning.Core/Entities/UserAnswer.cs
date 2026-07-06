namespace ELearning.Core.Entities;

public class UserAnswer : BaseEntity
{
    public Guid SectionAttemptId { get; set; }
    public Guid QuestionId { get; set; }
    public Guid AnswerId { get; set; }
    public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual SectionAttempt SectionAttempt { get; set; } = null!;
    public virtual Question Question { get; set; } = null!;
    public virtual Answer Answer { get; set; } = null!;
}
