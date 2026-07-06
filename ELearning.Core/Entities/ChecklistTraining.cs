namespace ELearning.Core.Entities;

public class ChecklistTraining : BaseEntity
{
    public Guid ChecklistId { get; set; }
    public Guid TrainingId { get; set; }
    public int OrderIndex { get; set; }

    // Navigation properties
    public virtual Checklist Checklist { get; set; } = null!;
    public virtual Training Training { get; set; } = null!;
}
