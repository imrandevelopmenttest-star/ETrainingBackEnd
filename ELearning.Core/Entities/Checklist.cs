namespace ELearning.Core.Entities;

public class Checklist : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public virtual ICollection<ChecklistTraining> ChecklistTrainings { get; set; } = new List<ChecklistTraining>();
    public virtual ICollection<UserChecklist> UserChecklists { get; set; } = new List<UserChecklist>();
}
