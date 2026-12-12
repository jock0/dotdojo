using DotDojo.Common.Infrastructure.Inbox;
using DotDojo.Common.Infrastructure.Outbox;
using DotDojo.Modules.Sessions.Application.Abstractions.Data;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Modules.Sessions.Infrastructure.Katas;
using DotDojo.Modules.Sessions.Infrastructure.Questions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Sessions.Infrastructure.Database;

public sealed class SessionsDbContext(DbContextOptions<SessionsDbContext> options) : DbContext(options), IUnitOfWork
{
    internal DbSet<SessionQuestion> Questions { get; set; }

    internal DbSet<QuizSession> Sessions { get; set; }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException("A session was changed by another request.", exception);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schemas.Sessions);

        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new InboxMessageConsumerConfiguration());
        modelBuilder.ApplyConfiguration(new SessionQuestionConfiguration());
        modelBuilder.ApplyConfiguration(new QuizSessionConfiguration());
    }
}
