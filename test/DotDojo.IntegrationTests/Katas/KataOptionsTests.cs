using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Sessions.Domain.Questions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Katas;

/// <summary>What the public pages need beyond a plain kata: level, skip, review of the misses, summaries.</summary>
public sealed class KataOptionsTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Theme = "dotnet.efcore";

    private static readonly JsonArray EfCoreFile =
        JsonNode.Parse(File.ReadAllText(Path.Combine(ContentFolder, $"{Theme}.json")))!.AsArray();

    private static readonly int QuestionsInBank = Directory.GetFiles(ContentFolder, "*.json")
        .Sum(file => JsonNode.Parse(File.ReadAllText(file))!.AsArray().Count);

    [Fact]
    public async Task Themes_Should_CountTheQuestionsOfEachLevel()
    {
        await LoadBankAsync();

        JsonArray themes = (await Client.GetFromJsonAsync<JsonArray>("api/themes"))!;
        JsonObject byLevel = themes.Single(t => t!["themeCode"]!.GetValue<string>() == Theme)!["questionCountByLevel"]!
            .AsObject();

        byLevel["Senior"]!.GetValue<int>().Should().Be(CountInFile("senior"));
        byLevel.Sum(l => l.Value!.GetValue<int>()).Should().Be(EfCoreFile.Count);
    }

    [Fact]
    public async Task Kata_Should_DrawOnlyTheChosenLevel()
    {
        await LoadBankAsync();

        Uri kata = await StartAsync(new { themeCode = Theme, questionCount = 50, level = "Senior" });

        JsonNode state = (await Client.GetFromJsonAsync<JsonNode>(kata))!;
        state["level"]!.GetValue<string>().Should().Be("Senior");
        state["questionCount"]!.GetValue<int>().Should().Be(CountInFile("senior"));
        state["nextQuestion"]!["level"]!.GetValue<string>().Should().Be("Senior");
    }

    [Fact]
    public async Task Kata_Should_RefuseAnUnknownLevel()
    {
        HttpResponseMessage started = await Client.PostAsJsonAsync(
            "api/katas",
            new { themeCode = Theme, level = "Grandmaster" });

        started.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Skip_Should_AskTheQuestionLast()
    {
        await LoadBankAsync();
        Uri kata = await StartAsync(new { themeCode = Theme, questionCount = 3 });
        string first = await NextQuestionIdAsync(kata);

        HttpResponseMessage skipped = await Client.PostAsJsonAsync($"{kata}/skips", new { questionId = first });

        skipped.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await NextQuestionIdAsync(kata)).Should().NotBe(first);
        await AnswerAsync(kata, await NextQuestionIdAsync(kata), right: true);
        await AnswerAsync(kata, await NextQuestionIdAsync(kata), right: true);
        (await NextQuestionIdAsync(kata)).Should().Be(first);
    }

    [Fact]
    public async Task Review_Should_StartAKataWithTheMissesOnly_AndListTheAnswers()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();
        Uri kata = await StartAsync(new { themeCode = Theme, questionCount = 3, learnerId });
        string missed = await NextQuestionIdAsync(kata);
        await AnswerAsync(kata, missed, right: false);
        await AnswerAsync(kata, await NextQuestionIdAsync(kata), right: true);
        await AnswerAsync(kata, await NextQuestionIdAsync(kata), right: true);

        JsonNode done = (await Client.GetFromJsonAsync<JsonNode>(kata))!;
        JsonArray answers = done["answers"]!.AsArray();
        answers.Should().HaveCount(3);
        answers.Should().ContainSingle(a => !a!["isCorrect"]!.GetValue<bool>())
            .Which!["questionId"]!.GetValue<string>().Should().Be(missed);
        answers[0]!["statement"]!["en"]!.GetValue<string>().Should().NotBe(missed, "the statement, not the id");

        HttpResponseMessage review = await Client.PostAsync(new Uri($"{kata}/review"), null);
        review.StatusCode.Should().Be(HttpStatusCode.Created);

        JsonNode again = (await Client.GetFromJsonAsync<JsonNode>(review.Headers.Location))!;
        again["questionCount"]!.GetValue<int>().Should().Be(1);
        again["nextQuestion"]!["id"]!.GetValue<string>().Should().Be(missed);
    }

    [Fact]
    public async Task Review_Should_BeRefused_WhileTheKataIsRunning()
    {
        await LoadBankAsync();
        Uri kata = await StartAsync(new { themeCode = Theme, questionCount = 2 });

        HttpResponseMessage review = await Client.PostAsync(new Uri($"{kata}/review"), null);

        review.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Summaries_Should_GiveTheStatements_InTheRequestedOrder()
    {
        await LoadBankAsync();
        string first = EfCoreFile[1]!["id"]!.GetValue<string>();
        string second = EfCoreFile[0]!["id"]!.GetValue<string>();

        JsonArray summaries = (await Client.GetFromJsonAsync<JsonArray>(
            $"api/questions/summaries?ids={first}&ids={second}&ids=dotnet.efcore-9999"))!;

        summaries.Select(s => s!["id"]!.GetValue<string>()).Should().Equal(first, second);
        summaries[0]!["statement"]!["en"]!.GetValue<string>()
            .Should().Be(EfCoreFile[1]!["statement"]!["en"]!.GetValue<string>());
        summaries[0]!.AsObject().Select(p => p.Key).Should().BeEquivalentTo("id", "themeCode", "level", "statement");
    }

    private static int CountInFile(string level) =>
        EfCoreFile.Count(q => q!["level"]!.GetValue<string>() == level);

    private async Task LoadBankAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);
    }

    private async Task<Uri> StartAsync(object request)
    {
        HttpResponseMessage started = await Client.PostAsJsonAsync("api/katas", request);
        started.StatusCode.Should().Be(HttpStatusCode.Created);
        return started.Headers.Location!;
    }

    private async Task<string> NextQuestionIdAsync(Uri kata)
    {
        JsonNode state = (await Client.GetFromJsonAsync<JsonNode>(kata))!;
        return state["nextQuestion"]!["id"]!.GetValue<string>();
    }

    private async Task AnswerAsync(Uri kata, string questionId, bool right)
    {
        SessionsDb.ChangeTracker.Clear();
        SessionQuestion question = await SessionsDb.Set<SessionQuestion>().SingleAsync(q => q.Id == questionId);
        string[] keys = right
            ? [.. question.CorrectKeys]
            : [question.Options.Select(o => o.Key).First(k => !question.CorrectKeys.Contains(k))];

        HttpResponseMessage answered = await Client.PostAsJsonAsync(
            $"{kata}/answers",
            new { questionId, selectedKeys = keys });
        answered.StatusCode.Should().Be(HttpStatusCode.OK, string.Create(CultureInfo.InvariantCulture, $"answer to {questionId}"));
    }
}
