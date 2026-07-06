namespace ELearning.Application.DTOs.Training;

public class TrainingDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int TimeLimitMinutes { get; set; }
    public decimal PassingScore { get; set; }
    public bool IsActive { get; set; }
    public string Status { get; set; } = "Draft";
    public bool IsMaintenanceMode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public int SectionCount { get; set; }
    public int QuestionCount { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public Guid? FolderId { get; set; }

    // Audit fields
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }

    // Training configuration
    public int AttemptsAllowed { get; set; }
    public bool IsMandatory { get; set; }
    public bool ShowResult { get; set; }
    public bool FastForward { get; set; }
    public bool ShowCertificate { get; set; }
    public bool HideContinue { get; set; }
    public bool RandomSections { get; set; }
    public int RandomSectionsCount { get; set; }
    public int Validity { get; set; }
}

public class CreateTrainingDto
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int TimeLimitMinutes { get; set; } = 60;
    public decimal PassingScore { get; set; } = 70.00m;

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
    public Guid? FolderId { get; set; }
    public Guid? OrganizationId { get; set; }

    // Audit - set by service from authenticated user
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
}

public class UpdateTrainingDto
{
    public string? Code { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public int? TimeLimitMinutes { get; set; }
    public decimal? PassingScore { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsMaintenanceMode { get; set; }
    public int? AttemptsAllowed { get; set; }
    public bool? IsMandatory { get; set; }
    public bool? ShowResult { get; set; }
    public bool? FastForward { get; set; }
    public bool? ShowCertificate { get; set; }
    public bool? HideContinue { get; set; }
    public bool? RandomSections { get; set; }
    public int? RandomSectionsCount { get; set; }
    public int? Validity { get; set; }

    // Audit - set by service from authenticated user
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }
}

public class TrainingDetailDto : TrainingDto
{
    public List<SectionDto> Sections { get; set; } = new();
}
