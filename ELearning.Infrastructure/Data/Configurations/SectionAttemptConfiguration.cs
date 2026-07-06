using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class SectionAttemptConfiguration : IEntityTypeConfiguration<SectionAttempt>
{
    public void Configure(EntityTypeBuilder<SectionAttempt> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.TrainingAttempt)
            .WithMany(x => x.SectionAttempts)
            .HasForeignKey(x => x.TrainingAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Section)
            .WithMany(x => x.SectionAttempts)
            .HasForeignKey(x => x.SectionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.TrainingAttemptId);
    }
}
