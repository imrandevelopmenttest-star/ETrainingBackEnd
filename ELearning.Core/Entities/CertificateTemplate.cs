namespace ELearning.Core.Entities;

public class CertificateTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty;           // e.g., "Default Pass Certificate"
    public string Type { get; set; } = string.Empty;           // "Pass" or "Fail"
    public string HtmlContent { get; set; } = string.Empty;    // HTML/CSS template content
    public string? Description { get; set; }                   // Description of this certificate
    public bool IsActive { get; set; } = true;
    public bool IsDefault { get; set; } = false;               // System default template

    // Organization scoping - null means system-wide template
    public Guid? OrganizationId { get; set; }

    // Navigation properties
    public virtual Organization? Organization { get; set; }
}

public static class CertificateTypes
{
    public const string Pass = "Pass";
    public const string Fail = "Fail";
}
