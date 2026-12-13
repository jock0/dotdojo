using DotDojo.Modules.Progression.Domain.Grades;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DotDojo.Modules.Progression.Infrastructure.Grades;

internal sealed class GradeResultConfiguration : IEntityTypeConfiguration<GradeResult>
{
    public void Configure(EntityTypeBuilder<GradeResult> builder)
    {
        builder.ToTable("grade_results");

        builder.HasKey(r => r.SessionId);

        builder.Property(r => r.Grade).HasConversion<string>().HasMaxLength(16);

        // The read of GetProgressQueryHandler: one learner's exams.
        builder.HasIndex(r => r.LearnerId);
    }
}
