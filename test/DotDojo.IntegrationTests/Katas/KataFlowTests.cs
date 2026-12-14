using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Questions.Application.Questions.RepublishQuestions;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Katas;

/// <summary>
/// From the question files to a completed kata: Questions publishes through its outbox, Sessions fills its
/// copy through its inbox, the kata runs over HTTP and its events leave the Sessions outbox.
/// </summary>
public sealed class KataFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Theme = "dotnet.efcore";

    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    [Fact]
    public async Task Import_Should_FillTheSessionsCopy()
    {
        await ImportAsync();

        (await WaitForCountAsync("sessions.questions", QuestionsInBank)).Should().Be(QuestionsInBank);
        (await WaitForCountAsync("sessions.inbox_pending", 0)).Should().Be(0);
        (await CountAsync("sessions.inbox_failed")).Should().Be(0);
    }

    [Fact]
    public async Task Kata_Should_RunOverHttp_AndPublishItsResult()
    {
        await ImportAsync();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);

        HttpResponseMessage started = await Client.PostAsJsonAsync("api/katas", new { themeCode = Theme, questionCount = 3 });
        started.StatusCode.Should().Be(HttpStatusCode.Created);
        started.Headers.Location.Should().NotBeNull();

        int correct = 0;
        for (int i = 0; i < 3; i++)
        {
            JsonNode kata = (await Client.GetFromJsonAsync<JsonNode>(started.Headers.Location))!;
            JsonNode next = kata["nextQuestion"]!;
            next["options"]!.AsArray().Should().NotBeEmpty();

            // A kata never reveals the answer before it is given: only these fields leave the API.
            // (The texts themselves may contain the word "correct", so the check is on field names.)
            next.AsObject().Select(p => p.Key).Should().BeEquivalentTo(
                "id", "level", "hasSeveralAnswers", "answerCount", "statement", "options");
            next["options"]!.AsArray().Should().AllSatisfy(option =>
                option!.AsObject().Select(p => p.Key).Should().BeEquivalentTo("key", "text"));

            string questionId = next["id"]!.GetValue<string>();
            string[] keys = [.. await CorrectKeysAsync(questionId)];
            if (i == 2)
            {
                // An unknown key is refused; then the last question is answered wrong on purpose.
                (await IsRejectedAsync(started.Headers.Location, questionId, ["Z"])).Should().BeTrue();
                keys = WrongKeys(next, keys);
            }

            HttpResponseMessage answered = await Client.PostAsJsonAsync(
                $"{started.Headers.Location}/answers",
                new { questionId, selectedKeys = keys });
            answered.StatusCode.Should().Be(HttpStatusCode.OK);

            JsonNode correction = (await answered.Content.ReadFromJsonAsync<JsonNode>())!;
            correction["isCorrect"]!.GetValue<bool>().Should().Be(i < 2);
            correction["explanation"]!["en"]!.GetValue<string>().Should().NotBeEmpty();
            correct += i < 2 ? 1 : 0;
        }

        JsonNode done = (await Client.GetFromJsonAsync<JsonNode>(started.Headers.Location))!;
        done["isCompleted"]!.GetValue<bool>().Should().BeTrue();
        done["correctCount"]!.GetValue<int>().Should().Be(correct);
        done["nextQuestion"].Should().BeNull();

        (await CountAsync("sessions.outbox_answered")).Should().Be(3);
        (await CountAsync("sessions.outbox_completed")).Should().Be(1);
        (await WaitForCountAsync("sessions.outbox_pending", 0)).Should().Be(0);
        (await CountAsync("sessions.outbox_failed")).Should().Be(0);
    }

    [Fact]
    public async Task Kata_Should_SayHowManyAnswersAreExpected_WithoutTheLetters()
    {
        await ImportAsync();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);

        // The smallest theme and level of the bank that hold a question with several answers: a kata of 50 draws
        // all of them, so the multiple one comes up.
        (string theme, string level) = Directory.GetFiles(ContentFolder, "*.json")
            .Select(file => Path.GetFileNameWithoutExtension(file))
            .SelectMany(code => PublishedQuestions(code).Select(q => (
                Theme: code,
                Level: q!["level"]!.GetValue<string>(),
                Type: q["type"]!.GetValue<string>())))
            .GroupBy(q => (q.Theme, q.Level))
            .Where(g => g.Any(q => q.Type == "multiple"))
            .OrderBy(g => g.Count())
            .Select(g => g.Key)
            .First();
        HttpResponseMessage started = await Client.PostAsJsonAsync(
            "api/katas",
            new { themeCode = theme, questionCount = QuizSession.MaxQuestions, level = char.ToUpperInvariant(level[0]) + level[1..] });
        started.StatusCode.Should().Be(HttpStatusCode.Created);

        int severalSeen = 0;
        while ((await Client.GetFromJsonAsync<JsonNode>(started.Headers.Location))!["nextQuestion"] is { } next)
        {
            string questionId = next["id"]!.GetValue<string>();
            string[] keys = [.. await CorrectKeysAsync(questionId)];

            next["answerCount"]!.GetValue<int>().Should().Be(keys.Length);
            next["hasSeveralAnswers"]!.GetValue<bool>().Should().Be(keys.Length > 1);
            next.ToJsonString().Should().NotContain("correctKeys", "the count says how many answers, never which");
            severalSeen += keys.Length > 1 ? 1 : 0;

            (await Client.PostAsJsonAsync($"{started.Headers.Location}/answers", new { questionId, selectedKeys = keys }))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        }

        severalSeen.Should().BePositive($"{theme} {level} holds a question with several answers");
    }

    [Fact]
    public async Task Kata_Should_RefuseAnUnknownTheme()
    {
        HttpResponseMessage started = await Client.PostAsJsonAsync("api/katas", new { themeCode = "dotnet.unknown" });

        started.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Republish_Should_NotDuplicateTheSessionsCopy()
    {
        await ImportAsync();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);

        Result<int> republished = await Sender.Send(new RepublishQuestionsCommand());

        republished.Value.Should().Be(QuestionsInBank);
        (await WaitForCountAsync("questions.outbox_pending", 0)).Should().Be(0);
        (await WaitForCountAsync("sessions.inbox_pending", 0)).Should().Be(0);
        (await CountAsync("sessions.questions")).Should().Be(QuestionsInBank);
        (await CountAsync("sessions.inbox_failed")).Should().Be(0);
    }

    private async Task ImportAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
    }

    private async Task<IReadOnlyList<string>> CorrectKeysAsync(string questionId)
    {
        SessionsDb.ChangeTracker.Clear();
        SessionQuestion question = await SessionsDb.Set<SessionQuestion>().SingleAsync(q => q.Id == questionId);
        return question.CorrectKeys;
    }

    private async Task<bool> IsRejectedAsync(Uri kata, string questionId, string[] keys)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync($"{kata}/answers", new { questionId, selectedKeys = keys });
        return response.StatusCode == HttpStatusCode.BadRequest;
    }

    private static string[] WrongKeys(JsonNode question, string[] correctKeys) =>
        [question["options"]!.AsArray().Select(o => o!["key"]!.GetValue<string>()).First(k => !correctKeys.Contains(k))];
}
