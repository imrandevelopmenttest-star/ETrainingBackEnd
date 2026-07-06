using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class TrainingAttemptConfiguration : IEntityTypeConfiguration<TrainingAttempt>
{
    public void Configure(EntityTypeBuilder<TrainingAttempt> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.UserTraining)
            .WithMany(x => x.TrainingAttempts)
            .HasForeignKey(x => x.UserTrainingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.CurrentSection)
            .WithMany()
            .HasForeignKey(x => x.CurrentSectionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.Status);
    }
}
