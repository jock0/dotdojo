using DotDojo.Modules.Progression.Domain.Questions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Progression.Infrastructure.Questions;

internal sealed class ProgressionQuestionConfiguration : IEntityTypeConfiguration<ProgressionQuestion>
{
    public void Configure(EntityTypeBuilder<ProgressionQuestion> builder)
    {
        builder.ToTable("questions");

        builder.HasKey(q => q.QuestionId);

        builder.Property(q => q.QuestionId).HasMaxLength(64);

        builder.Property(q => q.ThemeCode).HasMaxLength(64);

        builder.Ignore(q => q.IsAdvanced);

        // The belt read of GetProgressQueryHandler: the active questions of a theme, with their points.
        builder.HasIndex(q => new { q.ThemeCode, q.IsActive });
    }
}
