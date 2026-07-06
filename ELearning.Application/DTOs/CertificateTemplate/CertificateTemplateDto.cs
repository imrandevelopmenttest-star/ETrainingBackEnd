namespace ELearning.Application.DTOs.CertificateTemplate;

public class CertificateTemplateDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string HtmlContent { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public bool IsDefault { get; set; }
    public Guid? OrganizationId { get; set; }
    public string? OrganizationName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateCertificateTemplateDto
{
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string HtmlContent { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? OrganizationId { get; set; }
}

public class UpdateCertificateTemplateDto
{
    public string? Name { get; set; }
    public string? Type { get; set; }
    public string? HtmlContent { get; set; }
    public string? Description { get; set; }
    public bool? IsActive { get; set; }
}
