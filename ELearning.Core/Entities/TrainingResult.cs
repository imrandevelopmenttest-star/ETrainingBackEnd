namespace ELearning.Core.Entities;

public class TrainingResult : BaseEntity
{
    public Guid TrainingAttemptId { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectAnswers { get; set; }
    public decimal Score { get; set; }
    public bool IsPassed { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public virtual TrainingAttempt TrainingAttempt { get; set; } = null!;
}
