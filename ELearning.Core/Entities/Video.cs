namespace ELearning.Core.Entities;

public class Video : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int? DurationSeconds { get; set; }
    public string? ThumbnailPath { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? OrganizationId { get; set; }

    // For section copies (like questions)
    public Guid? TrainingId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? SourceVideoId { get; set; } // Points to the Full Bank video

    // Navigation properties
    public virtual Folder? Folder { get; set; }
    public virtual Organization? Organization { get; set; }
    public virtual Training? Training { get; set; }
    public virtual Section? Section { get; set; }
    public virtual Video? SourceVideo { get; set; }
    public virtual ICollection<Video> Copies { get; set; } = new List<Video>();
    public virtual ICollection<SectionVideo> SectionVideos { get; set; } = new List<SectionVideo>();
}
