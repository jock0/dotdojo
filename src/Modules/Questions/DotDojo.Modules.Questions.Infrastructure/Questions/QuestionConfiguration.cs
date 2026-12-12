using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.Domain.Themes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Questions.Infrastructure.Questions;

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("questions");

        builder.HasKey(q => q.Id);

        builder.Property(q => q.Id).HasMaxLength(64);

        builder.Property(q => q.ThemeCode).HasMaxLength(64);

        // Removing a theme must never remove its questions.
        builder.HasOne<Theme>().WithMany().HasForeignKey(q => q.ThemeCode).OnDelete(DeleteBehavior.Restrict);

        // Enums stored as text: the table reads without the code at hand.
        builder.Property(q => q.Level).HasConversion<string>().HasMaxLength(16);
        builder.Property(q => q.Type).HasConversion<string>().HasMaxLength(16);
        builder.Property(q => q.Status).HasConversion<string>().HasMaxLength(16);

        builder.ComplexProperty(q => q.Statement);
        builder.ComplexProperty(q => q.Explanation);
        builder.ComplexProperty(q => q.WeakVsSenior);
        builder.ComplexProperty(q => q.Source, source =>
        {
            source.Property(s => s.Title).HasMaxLength(300);
            source.Property(s => s.Url).HasMaxLength(500);
        });

        // Options and correct keys only make sense with their question: one JSON column each.
        // EF Core needs an IList: the read-only Options property is backed by the _options field.
        builder.Ignore(q => q.Options);
        builder.ComplexCollection<List<QuestionOption>, QuestionOption>(
            "_options",
            nameof(QuestionOption),
            options => options.ToJson("options"));
        builder.PrimitiveCollection(q => q.CorrectKeys);

        builder.HasIndex(q => new { q.ThemeCode, q.Status });
    }
}
