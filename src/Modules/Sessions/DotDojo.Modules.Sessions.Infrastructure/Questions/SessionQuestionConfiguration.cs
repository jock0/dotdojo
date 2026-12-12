using DotDojo.Modules.Sessions.Domain.Questions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Sessions.Infrastructure.Questions;

internal sealed class SessionQuestionConfiguration : IEntityTypeConfiguration<SessionQuestion>
{
    public void Configure(EntityTypeBuilder<SessionQuestion> builder)
    {
        builder.ToTable("questions");

        builder.HasKey(q => q.Id);

        builder.Property(q => q.Id).HasMaxLength(64);
        builder.Property(q => q.ThemeCode).HasMaxLength(64);
        builder.Property(q => q.Level).HasMaxLength(16);

        builder.ComplexProperty(q => q.Statement);
        builder.ComplexProperty(q => q.Explanation);

        // EF Core needs an IList: the read-only Options property is backed by the _options field.
        builder.Ignore(q => q.Options);
        builder.ComplexCollection<List<SessionOption>, SessionOption>(
            "_options",
            nameof(SessionOption),
            options => options.ToJson("options"));
        builder.PrimitiveCollection(q => q.CorrectKeys);

        // The draw of a kata: active questions of one theme.
        builder.HasIndex(q => new { q.ThemeCode, q.IsActive });
    }
}
