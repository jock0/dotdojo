using DotDojo.Modules.Progression.Domain.Katas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Progression.Infrastructure.Katas;

internal sealed class CompletedKataConfiguration : IEntityTypeConfiguration<CompletedKata>
{
    public void Configure(EntityTypeBuilder<CompletedKata> builder)
    {
        builder.ToTable("completed_katas");

        // One row per session: the session id is the natural key.
        builder.HasKey(k => k.SessionId);

        builder.Property(k => k.Mode).HasMaxLength(16);

        builder.HasIndex(k => k.LearnerId);
    }
}
