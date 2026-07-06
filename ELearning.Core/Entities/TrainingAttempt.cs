using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class TrainingAttempt : BaseEntity
{
    public Guid UserTrainingId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public int TimeSpentSeconds { get; set; }
    public Guid? CurrentSectionId { get; set; }
    public AttemptStatus Status { get; set; } = AttemptStatus.InProgress;

    // Navigation properties
    public virtual UserTraining UserTraining { get; set; } = null!;
    public virtual Section? CurrentSection { get; set; }
    public virtual ICollection<SectionAttempt> SectionAttempts { get; set; } = new List<SectionAttempt>();
    public virtual TrainingResult? TrainingResult { get; set; }
}
