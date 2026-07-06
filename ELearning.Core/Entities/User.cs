namespace ELearning.Core.Entities;

public class User : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool MustChangePassword { get; set; } = false;
    public string? PasswordResetToken { get; set; }
    public DateTime? PasswordResetTokenExpiry { get; set; }

    // Role relationship
    public Guid RoleId { get; set; }
    public virtual Role Role { get; set; } = null!;

    // Organization relationship (null for SuperAdmin)
    public Guid? OrganizationId { get; set; }
    public virtual Organization? Organization { get; set; }

    // Audit fields
    public Guid? CreatedById { get; set; }
    public string? CreatedByName { get; set; }
    public Guid? UpdatedById { get; set; }
    public string? UpdatedByName { get; set; }

    // Navigation properties
    public virtual ICollection<UserChecklist> UserChecklists { get; set; } = new List<UserChecklist>();
    public virtual ICollection<UserFolder> UserFolders { get; set; } = new List<UserFolder>();
    public virtual ICollection<UserTraining> UserTrainings { get; set; } = new List<UserTraining>();

    public string FullName => $"{FirstName} {LastName}";
}
