namespace ELearning.Application.DTOs.User;

public class UpdateUserDto
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Role { get; set; }
    public Guid? RoleId { get; set; }
    public bool? IsActive { get; set; }
    public Guid? OrganizationId { get; set; }
}
