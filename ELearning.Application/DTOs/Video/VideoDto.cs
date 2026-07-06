namespace ELearning.Application.DTOs.Video;

public class VideoDto
{
    public Guid Id { get; set; }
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
    public Guid? TrainingId { get; set; }
    public Guid? SectionId { get; set; }
    public Guid? SourceVideoId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateVideoDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid? FolderId { get; set; }
    public Guid? OrganizationId { get; set; }
}

public class UpdateVideoDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public Guid? FolderId { get; set; }
}
