using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ELearning.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Training> Trainings => Set<Training>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<Checklist> Checklists => Set<Checklist>();
    public DbSet<ChecklistTraining> ChecklistTrainings => Set<ChecklistTraining>();
    public DbSet<UserChecklist> UserChecklists => Set<UserChecklist>();
    public DbSet<UserFolder> UserFolders => Set<UserFolder>();
    public DbSet<UserTraining> UserTrainings => Set<UserTraining>();
    public DbSet<TrainingAttempt> TrainingAttempts => Set<TrainingAttempt>();
    public DbSet<SectionAttempt> SectionAttempts => Set<SectionAttempt>();
    public DbSet<UserAnswer> UserAnswers => Set<UserAnswer>();
    public DbSet<TrainingResult> TrainingResults => Set<TrainingResult>();
    public DbSet<Folder> Folders => Set<Folder>();
    public DbSet<FolderTraining> FolderTrainings => Set<FolderTraining>();
    public DbSet<SectionQuestion> SectionQuestions => Set<SectionQuestion>();
    public DbSet<SectionVideo> SectionVideos => Set<SectionVideo>();
    public DbSet<SectionDocument> SectionDocuments => Set<SectionDocument>();
    public DbSet<Video> Videos => Set<Video>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<CertificateTemplate> CertificateTemplates => Set<CertificateTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply all configurations from assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Configure RolePermission composite key
        modelBuilder.Entity<RolePermission>()
            .HasKey(rp => new { rp.RoleId, rp.PermissionId });

        modelBuilder.Entity<RolePermission>()
            .HasOne(rp => rp.Role)
            .WithMany(r => r.RolePermissions)
            .HasForeignKey(rp => rp.RoleId);

        modelBuilder.Entity<RolePermission>()
            .HasOne(rp => rp.Permission)
            .WithMany(p => p.RolePermissions)
            .HasForeignKey(rp => rp.PermissionId);

        // Configure User-Role relationship
        modelBuilder.Entity<User>()
            .HasOne(u => u.Role)
            .WithMany(r => r.Users)
            .HasForeignKey(u => u.RoleId);

        // Configure Video self-referencing relationship (Full Bank pattern)
        modelBuilder.Entity<Video>()
            .HasOne(v => v.SourceVideo)
            .WithMany(v => v.Copies)
            .HasForeignKey(v => v.SourceVideoId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Video>()
            .HasOne(v => v.Training)
            .WithMany()
            .HasForeignKey(v => v.TrainingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Video>()
            .HasOne(v => v.Section)
            .WithMany()
            .HasForeignKey(v => v.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Configure Document self-referencing relationship (Full Bank pattern)
        modelBuilder.Entity<Document>()
            .HasOne(d => d.SourceDocument)
            .WithMany(d => d.Copies)
            .HasForeignKey(d => d.SourceDocumentId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Document>()
            .HasOne(d => d.Training)
            .WithMany()
            .HasForeignKey(d => d.TrainingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Document>()
            .HasOne(d => d.Section)
            .WithMany()
            .HasForeignKey(d => d.SectionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Configure UserFolder relationships
        modelBuilder.Entity<UserFolder>()
            .HasOne(uf => uf.User)
            .WithMany(u => u.UserFolders)
            .HasForeignKey(uf => uf.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserFolder>()
            .HasOne(uf => uf.Folder)
            .WithMany(f => f.UserFolders)
            .HasForeignKey(uf => uf.FolderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<UserFolder>()
            .HasOne(uf => uf.AssignedBy)
            .WithMany()
            .HasForeignKey(uf => uf.AssignedById)
            .OnDelete(DeleteBehavior.NoAction);

        // Configure UserTraining -> UserFolder relationship
        modelBuilder.Entity<UserTraining>()
            .HasOne(ut => ut.UserFolder)
            .WithMany(uf => uf.UserTrainings)
            .HasForeignKey(ut => ut.UserFolderId)
            .OnDelete(DeleteBehavior.NoAction);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                    break;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
