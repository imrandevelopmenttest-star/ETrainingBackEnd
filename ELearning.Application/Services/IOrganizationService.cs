using ELearning.Application.DTOs.Organization;

namespace ELearning.Application.Services;

public interface IOrganizationService
{
    Task<IEnumerable<OrganizationDto>> GetAllOrganizationsAsync();
    Task<OrganizationDto?> GetOrganizationByIdAsync(Guid id);
    Task<OrganizationDto> CreateOrganizationAsync(CreateOrganizationDto dto);
    Task<OrganizationDto?> UpdateOrganizationAsync(Guid id, UpdateOrganizationDto dto);
    Task<bool> DeleteOrganizationAsync(Guid id);
}
