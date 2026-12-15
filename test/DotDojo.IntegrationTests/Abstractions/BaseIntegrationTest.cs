using System.Text.Json.Nodes;
using DotDojo.Modules.Questions.Infrastructure.Database;
using FluentAssertions;
using DotDojo.Modules.Sessions.Infrastructure.Database;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.IntegrationTests.Abstractions;

[Collection(nameof(IntegrationTestCollection))]
public abstract class BaseIntegrationTest : IAsyncLifetime
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(90);

    private static readonly Dictionary<string, string> CountQueries = new(StringComparer.Ordinal)
    {
        ["sessions.questions"] = "SELECT COUNT(*) AS [Value] FROM sessions.questions",
        ["sessions.inbox_pending"] = "SELECT COUNT(*) AS [Value] FROM sessions.inbox_messages WHERE processed_on_utc IS NULL",
        ["sessions.inbox_failed"] = "SELECT COUNT(*) AS [Value] FROM sessions.inbox_messages WHERE error IS NOT NULL",
        ["sessions.outbox_pending"] = "SELECT COUNT(*) AS [Value] FROM sessions.outbox_messages WHERE processed_on_utc IS NULL",
        ["sessions.outbox_failed"] = "SELECT COUNT(*) AS [Value] FROM sessions.outbox_messages WHERE error IS NOT NULL",
        ["sessions.outbox_answered"] = "SELECT COUNT(*) AS [Value] FROM sessions.outbox_messages WHERE type = 'QuestionAnsweredDomainEvent'",
        ["sessions.outbox_completed"] = "SELECT COUNT(*) AS [Value] FROM sessions.outbox_messages WHERE type = 'QuizCompletedDomainEvent'",
        ["questions.outbox_pending"] = "SELECT COUNT(*) AS [Value] FROM questions.outbox_messages WHERE processed_on_utc IS NULL",
        ["progression.answers"] = "SELECT COUNT(*) AS [Value] FROM progression.learner_answers",
        ["progression.questions"] = "SELECT COUNT(*) AS [Value] FROM progression.questions",
        ["progression.grades"] = "SELECT COUNT(*) AS [Value] FROM progression.grade_results",
        ["progression.katas"] = "SELECT COUNT(*) AS [Value] FROM progression.completed_katas",
        ["progression.inbox_pending"] = "SELECT COUNT(*) AS [Value] FROM progression.inbox_messages WHERE processed_on_utc IS NULL",
        ["progression.inbox_failed"] = "SELECT COUNT(*) AS [Value] FROM progression.inbox_messages WHERE error IS NOT NULL"
    };

    private readonly IServiceScope _scope;

    protected BaseIntegrationTest(IntegrationTestWebAppFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);

        _scope = factory.Services.CreateScope();
        Client = factory.CreateClient();
        Sender = _scope.ServiceProvider.GetRequiredService<ISender>();
        QuestionsDb = _scope.ServiceProvider.GetRequiredService<QuestionsDbContext>();
        SessionsDb = _scope.ServiceProvider.GetRequiredService<SessionsDbContext>();
    }

    protected HttpClient Client { get; }

    protected ISender Sender { get; }

    protected QuestionsDbContext QuestionsDb { get; }

    protected SessionsDbContext SessionsDb { get; }

    /// <summary>content/questions of the repository: the tests run on the real bank.</summary>
    protected static string ContentFolder { get; } = Path.Combine(FindRepositoryRoot(), "content", "questions");

    /// <summary>
    /// The total of the published questions of the bank: what Sessions and Progression receive after an import. Draft
    /// questions are imported but never published, so they never reach the other modules.
    /// </summary>
    protected static int PublishedQuestionsInBank { get; } = Directory.GetFiles(ContentFolder, "*.json")
        .Sum(file => PublishedQuestions(Path.GetFileNameWithoutExtension(file)).Count);

    /// <summary>The published questions of one theme file, in file order.</summary>
    protected static JsonArray PublishedQuestions(string themeCode) =>
        new([.. JsonNode.Parse(File.ReadAllText(Path.Combine(ContentFolder, $"{themeCode}.json")))!.AsArray()
            .Where(q => q!["status"]!.GetValue<string>() == "published")
            .Select(q => q!.DeepClone())]);

    public async Task InitializeAsync()
    {
        await QuestionsDb.Database.ExecuteSqlRawAsync(
            """
            DELETE FROM progression.inbox_message_consumers;
            DELETE FROM progression.inbox_messages;
            DELETE FROM progression.learner_answers;
            DELETE FROM progression.completed_katas;
            DELETE FROM progression.questions;
            DELETE FROM progression.grade_results;
            DELETE FROM sessions.inbox_message_consumers;
            DELETE FROM sessions.inbox_messages;
            DELETE FROM sessions.outbox_message_consumers;
            DELETE FROM sessions.outbox_messages;
            DELETE FROM sessions.quiz_sessions;
            DELETE FROM sessions.questions;
            DELETE FROM questions.outbox_message_consumers;
            DELETE FROM questions.outbox_messages;
            DELETE FROM questions.question_of_the_day_answers;
            DELETE FROM questions.questions;
            DELETE FROM questions.themes;
            """);
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        _scope.Dispose();
        return Task.CompletedTask;
    }

    protected async Task<int> CountAsync(string what) =>
        await SessionsDb.Database.SqlQueryRaw<int>(CountQueries[what]).SingleAsync();

    /// <summary>Waits until a count reaches the expected value: messages cross modules asynchronously.</summary>
    protected async Task<int> WaitForCountAsync(string what, int expected)
    {
        DateTime deadline = DateTime.UtcNow + Timeout;
        int count = await CountAsync(what);

        while (count != expected && DateTime.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            count = await CountAsync(what);
        }

        return count;
    }

    /// <summary>
    /// Waits like <see cref="WaitForCountAsync"/>, then fails on this step if the count was not reached:
    /// a slow flow is reported where it stalled, not by a later assertion.
    /// </summary>
    protected async Task ShouldReachAsync(string what, int expected)
    {
        int actual = await WaitForCountAsync(what, expected);

        actual.Should().Be(expected, "{0} should reach {1} within {2} s", what, expected, Timeout.TotalSeconds);
    }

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
