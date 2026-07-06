namespace ELearning.Core.Entities;

public class SectionDocument
{
    public Guid Id { get; set; }
    public Guid SectionId { get; set; }
    public Guid DocumentId { get; set; }
    public int OrderIndex { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Section Section { get; set; } = null!;
    public virtual Document Document { get; set; } = null!;
}
