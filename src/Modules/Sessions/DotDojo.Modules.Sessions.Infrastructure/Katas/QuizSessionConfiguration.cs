using DotDojo.Modules.Sessions.Domain.Katas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Sessions.Infrastructure.Katas;

internal sealed class QuizSessionConfiguration : IEntityTypeConfiguration<QuizSession>
{
    private const string RowVersion = "RowVersion";

    public void Configure(EntityTypeBuilder<QuizSession> builder)
    {
        builder.ToTable("quiz_sessions");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Mode).HasConversion<string>().HasMaxLength(16);
        builder.Property(s => s.ThemeCode).HasMaxLength(64);
        builder.Property(s => s.Level).HasMaxLength(16);

        // Question ids and answers only make sense with their session: one JSON column each.
        builder.Ignore(s => s.QuestionIds);
        builder.PrimitiveCollection<List<string>>("_questionIds").HasColumnName("question_ids");

        builder.Ignore(s => s.Answers);
        builder.ComplexCollection<List<SessionAnswer>, SessionAnswer>(
            "_answers",
            nameof(SessionAnswer),
            answers => answers.ToJson("answers"));

        builder.Property(s => s.Grade).HasConversion<string>().HasMaxLength(16);
        builder.Ignore(s => s.QuestionThemes);
        builder.PrimitiveCollection<List<string>>("_questionThemes").HasColumnName("question_themes");
        builder.Ignore(s => s.IsCompleted);
        builder.Ignore(s => s.CorrectCount);
        builder.Ignore(s => s.NextQuestionId);

        // Two answers sent at once (a double click) must not both be recorded.
        builder.Property<byte[]>(RowVersion).IsRowVersion();
    }
}
