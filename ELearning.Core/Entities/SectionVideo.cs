namespace ELearning.Core.Entities;

public class SectionVideo
{
    public Guid Id { get; set; }
    public Guid SectionId { get; set; }
    public Guid VideoId { get; set; }
    public int OrderIndex { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public virtual Section Section { get; set; } = null!;
    public virtual Video Video { get; set; } = null!;
}
