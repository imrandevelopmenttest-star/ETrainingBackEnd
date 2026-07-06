namespace ELearning.Application.DTOs.Assignment;

public class AssignChecklistDto
{
    public Guid UserId { get; set; }
    public Guid ChecklistId { get; set; }
    public DateTime? DueDate { get; set; }
}

public class AssignTrainingDto
{
    public Guid UserId { get; set; }
    public Guid TrainingId { get; set; }
    public DateTime? DueDate { get; set; }
}

public class BulkAssignTrainingDto
{
    public List<Guid> UserIds { get; set; } = new();
    public List<Guid> TrainingIds { get; set; } = new();
    public DateTime? DueDate { get; set; }
    public Guid? AssignedById { get; set; }
}

public class BulkAssignmentResultDto
{
    public int TotalAssignments { get; set; }
    public int SuccessfulAssignments { get; set; }
    public int SkippedAssignments { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class BulkAssignFolderDto
{
    public List<Guid> UserIds { get; set; } = new();
    public List<Guid> FolderIds { get; set; } = new();
    public DateTime? DueDate { get; set; }
    public Guid? AssignedById { get; set; }
}

public class UserChecklistDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid ChecklistId { get; set; }
    public string ChecklistTitle { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalTrainings { get; set; }
    public int CompletedTrainings { get; set; }
}

public class UserTrainingDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid TrainingId { get; set; }
    public string TrainingTitle { get; set; } = string.Empty;
    public string? TrainingCode { get; set; }
    public int TimeLimitMinutes { get; set; }
    public DateTime AssignedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public Guid? UserChecklistId { get; set; }
    public Guid? UserFolderId { get; set; }
    public Guid? AssignedById { get; set; }
    public string? AssignedByName { get; set; }

    // Expiry-related fields
    public DateTime? CompletedAt { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public bool IsExpired { get; set; }
    public bool IsExpiring { get; set; }
    public int? DaysUntilExpiry { get; set; }
    public int ValidityMonths { get; set; }

    // Maintenance mode
    public bool IsMaintenanceMode { get; set; }
}

public class UserFolderDto
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid FolderId { get; set; }
    public string FolderTitle { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public int TotalTrainings { get; set; }
    public int CompletedTrainings { get; set; }
    public Guid? AssignedById { get; set; }
    public string? AssignedByName { get; set; }
}
