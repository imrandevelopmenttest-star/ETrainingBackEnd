using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class UserChecklist : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid ChecklistId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.NotStarted;

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Checklist Checklist { get; set; } = null!;
    public virtual ICollection<UserTraining> UserTrainings { get; set; } = new List<UserTraining>();
}
