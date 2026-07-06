using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class UserFolder : BaseEntity
{
    public Guid UserId { get; set; }
    public Guid FolderId { get; set; }
    public Guid? AssignedById { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DueDate { get; set; }
    public AssignmentStatus Status { get; set; } = AssignmentStatus.NotStarted;

    // Navigation properties
    public virtual User User { get; set; } = null!;
    public virtual Folder Folder { get; set; } = null!;
    public virtual User? AssignedBy { get; set; }
    public virtual ICollection<UserTraining> UserTrainings { get; set; } = new List<UserTraining>();
}
