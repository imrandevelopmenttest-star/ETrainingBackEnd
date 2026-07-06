using ELearning.Application.DTOs.EmailTemplate;

namespace ELearning.Application.Services;

public interface IEmailTemplateService
{
    Task<IEnumerable<EmailTemplateDto>> GetAllAsync(Guid? organizationId = null);
    Task<IEnumerable<EmailTemplateDto>> GetByTypeAsync(string type, Guid? organizationId = null);
    Task<EmailTemplateDto?> GetByIdAsync(Guid id);
    Task<EmailTemplateDto?> GetByNameAsync(string name, Guid? organizationId = null);
    Task<EmailTemplateDto> CreateAsync(CreateEmailTemplateDto dto);
    Task<EmailTemplateDto?> UpdateAsync(Guid id, UpdateEmailTemplateDto dto);
    Task<bool> DeleteAsync(Guid id);
    Task<EmailTemplateDto?> GetEffectiveTemplateAsync(string name, Guid? organizationId);
}
