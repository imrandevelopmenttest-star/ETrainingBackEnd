namespace ELearning.Application.DTOs.Document;

public class DocumentDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public int? PageCount { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? OrganizationId { get; set; }
    public Guid? TrainingId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? SourceDocumentId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateDocumentDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? OrganizationId { get; set; }
}

public class UpdateDocumentDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public Guid? FolderId { get; set; }
}
