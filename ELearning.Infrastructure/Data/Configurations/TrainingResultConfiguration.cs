using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class TrainingResultConfiguration : IEntityTypeConfiguration<TrainingResult>
{
    public void Configure(EntityTypeBuilder<TrainingResult> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score)
            .HasPrecision(5, 2);

        builder.HasOne(x => x.TrainingAttempt)
            .WithOne(x => x.TrainingResult)
            .HasForeignKey<TrainingResult>(x => x.TrainingAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.TrainingAttemptId)
            .IsUnique();
    }
}
