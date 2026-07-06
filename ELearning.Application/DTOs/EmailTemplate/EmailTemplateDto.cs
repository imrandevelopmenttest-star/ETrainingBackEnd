namespace ELearning.Application.DTOs.EmailTemplate;

public class EmailTemplateDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateEmailTemplateDto
{
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? OrganizationId { get; set; }
}

public class UpdateEmailTemplateDto
{
    public string? Name { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public string? Type { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}

// Common email template types
public static class EmailTemplateTypes
{
    public const string Welcome = "Welcome";
    public const string PasswordReset = "PasswordReset";
    public const string TrainingAssignment = "TrainingAssignment";
    public const string TrainingCompletion = "TrainingCompletion";
    public const string TrainingReminder = "TrainingReminder";
    public const string ChecklistAssignment = "ChecklistAssignment";
    public const string ChecklistCompletion = "ChecklistCompletion";
    public const string AccountActivation = "AccountActivation";
    public const string AccountDeactivation = "AccountDeactivation";
    public const string FolderAssignment = "FolderAssignment";
}
