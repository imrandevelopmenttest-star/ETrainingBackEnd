using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class UserTraining : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid TrainingId { get; set; }
    public Guid? UserChecklistId { get; set; }
    public Guid? UserFolderId { get; set; }
    public Guid? AssignedById { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.NotStarted;

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Training Training { get; set; } = null!;
    public virtual User? AssignedBy { get; set; }
    public virtual UserChecklist? UserChecklist { get; set; }
    public virtual UserFolder? UserFolder { get; set; }
    public virtual ICollection<TrainingAttempt> TrainingAttempts { get; set; } = new List<TrainingAttempt>();
}
