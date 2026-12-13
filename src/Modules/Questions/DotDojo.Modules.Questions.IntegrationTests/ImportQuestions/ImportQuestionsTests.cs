using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Questions.Domain.Questions;
using DotDojo.Modules.Questions.IntegrationTests.Abstractions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.Modules.Questions.IntegrationTests.ImportQuestions;

public sealed class ImportQuestionsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly JsonNode[] Bank =
        [.. Directory.GetFiles(ContentFolder, "*.json").SelectMany(file => JsonNode.Parse(File.ReadAllText(file))!.AsArray())!];

    // Every question is imported, drafts included.
    private static readonly int QuestionsInBank = Bank.Length;

    // Only the published ones raise QuestionPublished: drafts wait for review.
    private static readonly int PublishedInBank = Bank.Count(q => q["status"]!.GetValue<string>() == "published");

    [Fact]
    public async Task Import_Should_LoadTheWholeBank()
    {
        Result<ImportQuestionsReport> result = await Sender.Send(new ImportQuestionsCommand(ContentFolder));

        result.IsSuccess.Should().BeTrue(result.IsFailure ? result.Error.Description : string.Empty);
        result.Value.Created.Should().Be(QuestionsInBank);
        result.Value.ThemesCreated.Should().Be(Directory.GetFiles(ContentFolder, "*.json").Length);
        (await CountAsync("questions")).Should().Be(QuestionsInBank);
    }

    [Fact]
    public async Task Import_Should_BeIdempotent()
    {
        await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        int outboxAfterFirstImport = await CountAsync("outbox_messages");

        Result<ImportQuestionsReport> second = await Sender.Send(new ImportQuestionsCommand(ContentFolder));

        second.Value.Should().Be(new ImportQuestionsReport(Created: 0, Updated: 0, Unchanged: QuestionsInBank, ThemesCreated: 0));
        (await CountAsync("questions")).Should().Be(QuestionsInBank);
        (await CountAsync("outbox_messages")).Should().Be(outboxAfterFirstImport, "an unchanged question publishes nothing");
    }

    [Fact]
    public async Task Import_Should_ReviseQuestion_WhenVersionIncreases()
    {
        string folder = CopyContent();
        await Sender.Send(new ImportQuestionsCommand(folder));

        string file = Path.Combine(folder, "dotnet.efcore.json");
        JsonArray questions = JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsArray();
        string id = questions[0]!["id"]!.GetValue<string>();
        // One above the current version, whatever the content says: the bank keeps evolving.
        int nextVersion = questions[0]!["version"]!.GetValue<int>() + 1;
        questions[0]!["version"] = nextVersion;
        questions[0]!["level"] = "expert";
        await File.WriteAllTextAsync(file, questions.ToJsonString());

        Result<ImportQuestionsReport> result = await Sender.Send(new ImportQuestionsCommand(folder));

        result.Value.Updated.Should().Be(1);
        result.Value.Unchanged.Should().Be(QuestionsInBank - 1);

        DbContext.ChangeTracker.Clear();
        Question revised = await DbContext.Set<Question>().SingleAsync(q => q.Id == id);
        revised.Version.Should().Be(nextVersion);
        revised.Level.Should().Be(QuestionLevel.Expert);
    }

    [Fact]
    public async Task Import_Should_WriteNothing_WhenOneQuestionIsInvalid()
    {
        string folder = CopyContent();
        string file = Path.Combine(folder, "scrum.events.json");
        JsonArray questions = JsonNode.Parse(await File.ReadAllTextAsync(file))!.AsArray();
        questions[0]!["correct"] = new JsonArray("A", "B");
        await File.WriteAllTextAsync(file, questions.ToJsonString());

        Result<ImportQuestionsReport> result = await Sender.Send(new ImportQuestionsCommand(folder));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().BeOfType<ValidationError>()
            .Which.Errors.Select(e => e.Code).Should().Contain("Questions.SingleNeedsOneCorrect");
        (await CountAsync("questions")).Should().Be(0);
    }

    [Fact]
    public async Task Outbox_Should_PublishEveryImportedQuestion()
    {
        await Sender.Send(new ImportQuestionsCommand(ContentFolder));

        (await CountAsync("outbox_messages")).Should().Be(PublishedInBank, "each published question raises one event");

        int pending = PublishedInBank;
        DateTime deadline = DateTime.UtcNow.AddSeconds(60);
        while (pending > 0 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            pending = await CountAsync("outbox_messages_pending");
        }

        pending.Should().Be(0, "the outbox job processes the batch within a minute");
        (await CountAsync("outbox_messages_failed")).Should().Be(0);
        (await CountAsync("outbox_message_consumers")).Should().Be(PublishedInBank, "each event is handled exactly once");
    }

    private static string CopyContent()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dotdojo-import-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        foreach (string file in Directory.GetFiles(ContentFolder, "*.json"))
        {
            File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
        }

        return folder;
    }
}
