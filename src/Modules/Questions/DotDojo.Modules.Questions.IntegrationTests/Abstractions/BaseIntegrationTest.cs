using DotDojo.Modules.Questions.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Modules.Questions.IntegrationTests.Abstractions;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest : IAsyncLifetime
{
    private readonly IServiceScope _scope;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _scope = factory.Services.CreateScope();
        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        DbContext = _scope.ServiceProvider.GetRequiredService<QuestionsDbContext>();
    }

    protected ISender Sender { get; }

    protected QuestionsDbContext DbContext { get; }

    /// <summary>content/questions of the repository: the tests import the real bank.</summary>
    protected static string ContentFolder { get; } = Path.Combine(FindRepositoryRoot(), "content", "questions");

    public async Task InitializeAsync()
    {
        await DbContext.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM questions.inbox_message_consumers;
            DELETE FROM questions.inbox_messages;
            DELETE FROM questions.outbox_message_consumers;
            DELETE FROM questions.outbox_messages;
            DELETE FROM questions.questions;
            DELETE FROM questions.themes;
            """);
    }

    public Task DisposeAsync()
    {
        _scope.Dispose();
        return Task.CompletedTask;
    }

    private static readonly Dictionary<string, string> CountQueries = new(StringComparer.Ordinal)
    {
        ["questions"] = "SELECT COUNT(*) AS [Value] FROM questions.questions",
        ["themes"] = "SELECT COUNT(*) AS [Value] FROM questions.themes",
        ["outbox_messages"] = "SELECT COUNT(*) AS [Value] FROM questions.outbox_messages",
        ["outbox_messages_pending"] = "SELECT COUNT(*) AS [Value] FROM questions.outbox_messages WHERE processed_on_utc IS NULL",
        ["outbox_messages_failed"] = "SELECT COUNT(*) AS [Value] FROM questions.outbox_messages WHERE error IS NOT NULL",
        ["outbox_message_consumers"] = "SELECT COUNT(*) AS [Value] FROM questions.outbox_message_consumers"
    };

    protected async Task<int> CountAsync(string what) =>
        await DbContext.Database.SqlQueryRaw<int>(CountQueries[what]).SingleAsync();

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DotDojo.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("DotDojo.slnx not found above the test folder");
    }
}
