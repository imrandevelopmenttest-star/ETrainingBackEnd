namespace ELearning.Core.Entities;

public class EmailTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty;           // e.g., "WelcomeEmail", "PasswordReset"
    public string Subject { get; set; } = string.Empty;        // Email subject line
    public string Body { get; set; } = string.Empty;           // HTML body content
    public string Type { get; set; } = string.Empty;           // Template type category
    public string? Description { get; set; }                   // Description of when this template is used
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; } = false;               // System default template

    // Organization scoping - null means system-wide template
    public Guid? OrganizationId { get; set; }

    // Navigation properties
    public virtual Organization? Organization { get; set; }
}
