using DotDojo.Modules.Questions.Domain.Answers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Questions.Infrastructure.Answers;

internal sealed class DailyAnswerCountConfiguration : IEntityTypeConfiguration<DailyAnswerCount>
{
    internal const string Table = "question_of_the_day_answers";

    public void Configure(EntityTypeBuilder<DailyAnswerCount> builder)
    {
        // Totals per day only: nothing in this table points to a person (no address, cookie, agent or learner).
        builder.ToTable(Table);

        builder.HasKey(c => new { c.Day, c.QuestionId, c.Source, c.Channel, c.Option, c.IsCorrect });

        builder.Property(c => c.QuestionId).HasMaxLength(64);
        builder.Property(c => c.Source).HasMaxLength(253);
        builder.Property(c => c.Channel).HasConversion<string>().HasMaxLength(16);
        builder.Property(c => c.Option).HasMaxLength(16);
    }
}
