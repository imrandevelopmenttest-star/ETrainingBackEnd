namespace ELearning.Core.Entities;

public class Section : BaseEntity
{
    public Guid TrainingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int OrderIndex { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool RandomQuestions { get; set; } = false;
    public int? RandomQuestionsCount { get; set; }

    // Audit fields
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }

    // Navigation properties
    public virtual User? CreatedBy { get; set; }
    public virtual User? UpdatedBy { get; set; }
    public virtual Training Training { get; set; } = null!;
    public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
    public virtual ICollection<SectionQuestion> SectionQuestions { get; set; } = new List<SectionQuestion>();
    public virtual ICollection<SectionVideo> SectionVideos { get; set; } = new List<SectionVideo>();
    public virtual ICollection<SectionDocument> SectionDocuments { get; set; } = new List<SectionDocument>();
    public virtual ICollection<SectionAttempt> SectionAttempts { get; set; } = new List<SectionAttempt>();
}
