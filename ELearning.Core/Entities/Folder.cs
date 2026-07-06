namespace ELearning.Core.Entities;

public class Folder : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? LogoUrl { get; set; }
    public string Status { get; set; } = "draft"; // draft, published, archived
    public bool IsActive { get; set; } = true;
    public Guid? CreatedById { get; set; }

    // Organization relationship
    public Guid? OrganizationId { get; set; }
    public virtual Organization? Organization { get; set; }

    // Navigation properties
    public virtual User? CreatedBy { get; set; }
    public virtual ICollection<FolderTraining> FolderTrainings { get; set; } = new List<FolderTraining>();
    public virtual ICollection<Training> Trainings { get; set; } = new List<Training>();
    public virtual ICollection<UserFolder> UserFolders { get; set; } = new List<UserFolder>();
}

public class FolderTraining : BaseEntity
{
    public Guid FolderId { get; set; }
    public Guid TrainingId { get; set; }
    public int OrderIndex { get; set; }

    // Navigation properties
    public virtual Folder Folder { get; set; } = null!;
    public virtual Training Training { get; set; } = null!;
}
