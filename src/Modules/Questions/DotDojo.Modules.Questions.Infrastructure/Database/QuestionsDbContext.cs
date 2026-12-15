using DotDojo.Common.Infrastructure.Inbox;
using DotDojo.Common.Infrastructure.Outbox;
using DotDojo.Modules.Questions.Application.Abstractions.Data;
using DotDojo.Modules.Questions.Domain.Answers;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.Domain.Themes;
using DotDojo.Modules.Questions.Infrastructure.Answers;
using DotDojo.Modules.Questions.Infrastructure.Questions;
using DotDojo.Modules.Questions.Infrastructure.Themes;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Questions.Infrastructure.Database;

public sealed class QuestionsDbContext(DbContextOptions<QuestionsDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<Question> Questions { get; set; }

    internal DbSet<Theme> Themes { get; set; }

    internal DbSet<DailyAnswerCount> DailyAnswerCounts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Questions);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new ThemeConfiguration());
        modelBuilder.ApplyConfiguration(new QuestionConfiguration());
        modelBuilder.ApplyConfiguration(new DailyAnswerCountConfiguration());
    }
}
