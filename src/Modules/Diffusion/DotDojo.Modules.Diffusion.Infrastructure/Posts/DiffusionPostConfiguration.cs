using DotDojo.Modules.Diffusion.Domain.Posts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Diffusion.Infrastructure.Posts;

internal sealed class DiffusionPostConfiguration : IEntityTypeConfiguration<DiffusionPost>
{
    public void Configure(EntityTypeBuilder<DiffusionPost> builder)
    {
        builder.ToTable("posts");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Channel).HasMaxLength(32);
        builder.Property(p => p.Language).HasMaxLength(2);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.PostUrn).HasMaxLength(128);
        builder.Property(p => p.Error).HasMaxLength(DiffusionPost.ErrorMaxLength);

        // One post per day and channel: a second run of the same day, even concurrent, can never post again.
        builder.HasIndex(p => new { p.QuestionDay, p.Channel }).IsUnique();
    }
}
