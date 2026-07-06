namespace ELearning.Application.DTOs.Permission;

public class PermissionResponseDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CreatePermissionDto
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
}

public class UpdatePermissionDto
{
    public string? Name { get; set; }
    public string? DisplayName { get; set; }
    public string? Module { get; set; }
}
