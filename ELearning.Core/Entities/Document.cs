namespace ELearning.Core.Entities;

public class Document : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int? PageCount { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? OrganizationId { get; set; }

    // For section copies (like questions)
    public Guid? TrainingId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? SourceDocumentId { get; set; } // Points to the Full Bank document

    // Navigation properties
    public virtual Folder? Folder { get; set; }
    public virtual Organization? Organization { get; set; }
    public virtual Training? Training { get; set; }
    public virtual Section? Section { get; set; }
    public virtual Document? SourceDocument { get; set; }
    public virtual ICollection<Document> Copies { get; set; } = new List<Document>();
    public virtual ICollection<SectionDocument> SectionDocuments { get; set; } = new List<SectionDocument>();
}
