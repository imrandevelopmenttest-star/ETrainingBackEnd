using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class SectionDocumentConfiguration : IEntityTypeConfiguration<SectionDocument>
{
    public void Configure(EntityTypeBuilder<SectionDocument> builder)
    {
        builder.HasKey(sd => sd.Id);

        // Unique constraint: same document cannot be in same section twice
        builder.HasIndex(sd => new { sd.SectionId, sd.DocumentId })
            .IsUnique();

        builder.HasOne(sd => sd.Section)
            .WithMany(s => s.SectionDocuments)
            .HasForeignKey(sd => sd.SectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sd => sd.Document)
            .WithMany(d => d.SectionDocuments)
            .HasForeignKey(sd => sd.DocumentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
