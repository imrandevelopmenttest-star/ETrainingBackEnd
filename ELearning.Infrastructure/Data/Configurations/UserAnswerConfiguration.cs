using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class UserAnswerConfiguration : IEntityTypeConfiguration<UserAnswer>
{
    public void Configure(EntityTypeBuilder<UserAnswer> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.SectionAttempt)
            .WithMany(x => x.UserAnswers)
            .HasForeignKey(x => x.SectionAttemptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Question)
            .WithMany(x => x.UserAnswers)
            .HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(x => x.Answer)
            .WithMany(x => x.UserAnswers)
            .HasForeignKey(x => x.AnswerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(x => x.SectionAttemptId);
    }
}
