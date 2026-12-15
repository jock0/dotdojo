using DotDojo.Modules.Diffusion.Domain.Connections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Diffusion.Infrastructure.Connections;

internal sealed class LinkedInConnectionConfiguration : IEntityTypeConfiguration<LinkedInConnection>
{
    public void Configure(EntityTypeBuilder<LinkedInConnection> builder)
    {
        builder.ToTable("connections");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Channel).HasMaxLength(32);
        builder.Property(c => c.AuthorUrn).HasMaxLength(128);
        // LinkedIn tokens are about 500 characters and may grow to 1000; encrypted and base64url, about twice that.
        builder.Property(c => c.ProtectedAccessToken).HasMaxLength(LinkedInConnection.ProtectedTokenMaxLength);
        builder.Property(c => c.Scope).HasMaxLength(256);

        // One connection per channel: a new token replaces the previous one.
        builder.HasIndex(c => c.Channel).IsUnique();
    }
}
