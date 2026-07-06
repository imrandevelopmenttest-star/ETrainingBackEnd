namespace ELearning.Core.Entities;

public class Permission : BaseEntity
{
    public string Name { get; set; } = string.Empty;        // e.g., "users.create"
    public string DisplayName { get; set; } = string.Empty; // e.g., "Create Users"
    public string Module { get; set; } = string.Empty;      // e.g., "Users"

    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
