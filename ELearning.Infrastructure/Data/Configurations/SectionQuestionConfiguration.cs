using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class SectionQuestionConfiguration : IEntityTypeConfiguration<SectionQuestion>
{
    public void Configure(EntityTypeBuilder<SectionQuestion> builder)
    {
        builder.HasKey(sq => sq.Id);

        // Unique constraint: same question cannot be in same section twice
        builder.HasIndex(sq => new { sq.SectionId, sq.QuestionId })
            .IsUnique();

        builder.HasOne(sq => sq.Section)
            .WithMany(s => s.SectionQuestions)
            .HasForeignKey(sq => sq.SectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sq => sq.Question)
            .WithMany(q => q.SectionQuestions)
            .HasForeignKey(sq => sq.QuestionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
