using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.QuestionText)
            .IsRequired();

        builder.HasMany(x => x.Answers)
            .WithOne(x => x.Question)
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ParentQuestion)
            .WithMany(x => x.ChildQuestions)
            .HasForeignKey(x => x.ParentQuestionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.ParentAnswer)
            .WithMany(x => x.BranchQuestions)
            .HasForeignKey(x => x.ParentAnswerId)
            .OnDelete(DeleteBehavior.NoAction);

        // Training relationship
        builder.HasOne(x => x.Training)
            .WithMany()
            .HasForeignKey(x => x.TrainingId)
            .OnDelete(DeleteBehavior.NoAction);

        // Source question relationship (for replicas)
        builder.HasOne(x => x.SourceQuestion)
            .WithMany(x => x.Replicas)
            .HasForeignKey(x => x.SourceQuestionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => new { x.SectionId, x.OrderIndex });
        builder.HasIndex(x => x.TrainingId);
        builder.HasIndex(x => x.SourceQuestionId);
    }
}
