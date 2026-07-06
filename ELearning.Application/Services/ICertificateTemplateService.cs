using ELearning.Application.DTOs.CertificateTemplate;

namespace ELearning.Application.Services;

public interface ICertificateTemplateService
{
    Task<IEnumerable<CertificateTemplateDto>> GetAllAsync(Guid? organizationId = null);
    Task<IEnumerable<CertificateTemplateDto>> GetByTypeAsync(string type, Guid? organizationId = null);
    Task<CertificateTemplateDto?> GetByIdAsync(Guid id);
    Task<CertificateTemplateDto?> GetEffectiveTemplateAsync(string type, Guid? organizationId);
    Task<CertificateTemplateDto> CreateAsync(CreateCertificateTemplateDto dto);
    Task<CertificateTemplateDto?> UpdateAsync(Guid id, UpdateCertificateTemplateDto dto);
    Task<bool> DeleteAsync(Guid id);
}
