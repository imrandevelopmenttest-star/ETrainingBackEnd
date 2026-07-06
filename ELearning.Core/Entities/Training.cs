using ELearning.Core.Enums;

namespace ELearning.Core.Entities;

public class Training : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int TimeLimitMinutes { get; set; } = 60;
    public decimal PassingScore { get; set; } = 70.00m;
    public bool IsActive { get; set; } = true;
    public TrainingStatus Status { get; set; } = TrainingStatus.Draft;
    public bool IsMaintenanceMode { get; set; } = false;

    // Training configuration
    public int AttemptsAllowed { get; set; } = 2;
    public bool IsMandatory { get; set; } = true;
    public bool ShowResult { get; set; } = true;
    public bool FastForward { get; set; } = true;
    public bool ShowCertificate { get; set; } = true;
    public bool HideContinue { get; set; } = false;
    public bool RandomSections { get; set; } = false;
    public int RandomSectionsCount { get; set; } = 0;
    public int Validity { get; set; } = 1;

    // Organization scoping
    public Guid? OrganizationId { get; set; }

    // Audit fields
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }

    // Navigation properties
    public virtual User? CreatedBy { get; set; }
    public virtual User? UpdatedBy { get; set; }
    public virtual Organization? Organization { get; set; }
    public virtual ICollection<Section> Sections { get; set; } = new List<Section>();
    public virtual ICollection<FolderTraining> FolderTrainings { get; set; } = new List<FolderTraining>();
    public virtual ICollection<ChecklistTraining> ChecklistTrainings { get; set; } = new List<ChecklistTraining>();
    public virtual ICollection<UserTraining> UserTrainings { get; set; } = new List<UserTraining>();
}
