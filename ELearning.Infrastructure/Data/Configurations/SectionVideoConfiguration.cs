using ELearning.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ELearning.Infrastructure.Data.Configurations;

public class SectionVideoConfiguration : IEntityTypeConfiguration<SectionVideo>
{
    public void Configure(EntityTypeBuilder<SectionVideo> builder)
    {
        builder.HasKey(sv => sv.Id);

        // Unique constraint: same video cannot be in same section twice
        builder.HasIndex(sv => new { sv.SectionId, sv.VideoId })
            .IsUnique();

        builder.HasOne(sv => sv.Section)
            .WithMany(s => s.SectionVideos)
            .HasForeignKey(sv => sv.SectionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sv => sv.Video)
            .WithMany(v => v.SectionVideos)
            .HasForeignKey(sv => sv.VideoId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
