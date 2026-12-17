using DotDojo.Common.Infrastructure.Inbox;
using DotDojo.Common.Infrastructure.Outbox;
using DotDojo.Modules.Progression.Application.Abstractions.Data;
using DotDojo.Modules.Progression.Domain.Answers;
using DotDojo.Modules.Progression.Domain.Grades;
using DotDojo.Modules.Progression.Domain.Katas;
using DotDojo.Modules.Progression.Domain.Questions;
using DotDojo.Modules.Progression.Infrastructure.Answers;
using DotDojo.Modules.Progression.Infrastructure.Grades;
using DotDojo.Modules.Progression.Infrastructure.Katas;
using DotDojo.Modules.Progression.Infrastructure.Questions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Progression.Infrastructure.Database;

/// <summary>Write side of Progression. Reads go through Dapper (ADR 0006).</summary>
public sealed class ProgressionDbContext(DbContextOptions<ProgressionDbContext> options)
    : DbContext(options), IUnitOfWork
{
    internal DbSet<LearnerAnswer> Answers { get; set; }

    internal DbSet<CompletedKata> CompletedKatas { get; set; }

    internal DbSet<ProgressionQuestion> Questions { get; set; }

    internal DbSet<GradeResult> GradeResults { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Progression);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new LearnerAnswerConfiguration());
        modelBuilder.ApplyConfiguration(new CompletedKataConfiguration());
        modelBuilder.ApplyConfiguration(new ProgressionQuestionConfiguration());
        modelBuilder.ApplyConfiguration(new GradeResultConfiguration());
    }
}
