using DotDojo.Modules.Progression.Domain.Answers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Progression.Infrastructure.Answers;

internal sealed class LearnerAnswerConfiguration : IEntityTypeConfiguration<LearnerAnswer>
{
    public void Configure(EntityTypeBuilder<LearnerAnswer> builder)
    {
        builder.ToTable("learner_answers");

        builder.HasKey(a => a.Id);

        builder.Property(a => a.QuestionId).HasMaxLength(64);
        builder.Property(a => a.ThemeCode).HasMaxLength(64);

        // A question is answered once per session: the database refuses a duplicate even if a check is missed.
        builder.HasIndex(a => new { a.SessionId, a.QuestionId }).IsUnique();

        // The reads of GetProgressQueryHandler: one learner, per theme or per question, latest first.
        builder.HasIndex(a => new { a.LearnerId, a.ThemeCode, a.AnsweredOnUtc });
    }
}
