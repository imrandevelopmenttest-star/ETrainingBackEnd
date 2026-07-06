namespace ELearning.Application.DTOs.Folder;

public class FolderDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string Status { get; set; } = "draft";
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? CreatedById { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public List<FolderTrainingDto> Trainings { get; set; } = new();
}

public class FolderTrainingDto
{
    public Guid TrainingId { get; set; }
    public string TrainingCode { get; set; } = string.Empty;
    public string TrainingTitle { get; set; } = string.Empty;
    public string TrainingStatus { get; set; } = string.Empty;
    public int OrderIndex { get; set; }
}

public class CreateFolderDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public Guid? OrganizationId { get; set; }
}

public class UpdateFolderDto
{
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string? Status { get; set; }
}

public class AddTrainingToFolderDto
{
    public Guid TrainingId { get; set; }
    public int? OrderIndex { get; set; }
}
