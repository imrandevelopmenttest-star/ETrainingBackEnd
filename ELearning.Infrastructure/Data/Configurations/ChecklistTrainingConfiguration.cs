using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class ChecklistTrainingConfiguration : IEntityTypeConfiguration<ChecklistTraining>
{
    public void Configure(EntityTypeBuilder<ChecklistTraining> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.Checklist)
            .WithMany(x => x.ChecklistTrainings)
            .HasForeignKey(x => x.ChecklistId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Training)
            .WithMany(x => x.ChecklistTrainings)
            .HasForeignKey(x => x.TrainingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.ChecklistId, x.TrainingId })
            .IsUnique();
    }
}
