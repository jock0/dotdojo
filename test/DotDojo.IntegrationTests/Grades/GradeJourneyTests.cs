using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Sessions.Domain.Questions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Grades;

/// <summary>
/// The way to a belt, end to end (ADR 0011): white; no exam offered under the pass mark; katas in every family up to
/// it; then the one exam of the belt, drawn from the five families, and its result, detailed by family.
/// </summary>
public sealed class GradeJourneyTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    // One theme per family, at a yellow level (junior or medior) where the bank holds at least 5 questions.
    private static readonly (string Theme, string Level)[] Language = [("dotnet.csharp", "Junior")];
    private static readonly (string Theme, string Level)[] Architecture = [("dotnet.architecture", "Junior")];
    private static readonly (string Theme, string Level)[] Others =
        [("dotnet.efcore", "Medior"), ("scrum.theory", "Junior"), ("dotnet.ai", "Junior")];

    [Fact]
    public async Task White_Should_ReachTheYellowPassMark_ThenPassTheMixedExam()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        // White: the yellow exam is the next one, not offered yet.
        JsonNode yellow = await NextGradeAsync(learnerId);
        yellow["grade"]!.GetValue<string>().Should().Be("Yellow");
        yellow["ready"]!.GetValue<bool>().Should().BeFalse("no exam button under the pass mark");
        yellow["familiesNeedingAnswers"]!.AsArray().Should().HaveCount(5);

        // Language and Architecture right, 5 answers each: 25 + 25 = 50 %, still under 70 %.
        await PlayRightAsync(learnerId, [.. Language, .. Architecture]);
        await WaitForAnswersAsync(learnerId, 10);
        yellow = await NextGradeAsync(learnerId);
        yellow["readinessPercent"]!.GetValue<int>().Should().Be(50);
        yellow["ready"]!.GetValue<bool>().Should().BeFalse();
        Family(yellow, "Language")["answers"]!.GetValue<int>().Should().Be(5);
        Family(yellow, "Scrum")["answers"]!.GetValue<int>().Should().Be(0);

        // Every family right: 100 %, the button appears.
        await PlayRightAsync(learnerId, Others);
        await WaitForAnswersAsync(learnerId, 25);
        yellow = await NextGradeAsync(learnerId);
        yellow["readinessPercent"]!.GetValue<int>().Should().Be(100);
        yellow["ready"]!.GetValue<bool>().Should().BeTrue();

        // The exam of the belt: 20 questions from the five families with their fixed weights, no clock.
        HttpResponseMessage started = await Client.PostAsJsonAsync("api/grade-exams", new { learnerId, grade = "Yellow" });
        started.StatusCode.Should().Be(HttpStatusCode.Created);
        Uri exam = started.Headers.Location!;
        JsonArray questions = (await Client.GetFromJsonAsync<JsonNode>(exam))!["questions"]!.AsArray();
        questions.GroupBy(q => ThemeFamilies.Of(q!["themeCode"]!.GetValue<string>()).ToString())
            .ToDictionary(g => g.Key, g => g.Count())
            .Should().BeEquivalentTo(new Dictionary<string, int>
            {
                ["Language"] = 5,
                ["Architecture"] = 5,
                ["Data"] = 4,
                ["Scrum"] = 4,
                ["Practices"] = 2
            });

        foreach (JsonNode? question in questions)
        {
            string id = question!["id"]!.GetValue<string>();
            HttpResponseMessage answered = await Client.PutAsJsonAsync($"{exam}/answers/{id}", new { selectedKeys = await CorrectKeysAsync(id) });
            answered.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        (await Client.PostAsync(new Uri($"{exam}/finish"), null)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        // The result: passed, every question corrected, each with its theme for the detail by family.
        JsonNode done = (await Client.GetFromJsonAsync<JsonNode>(exam))!;
        done["passed"]!.GetValue<bool>().Should().BeTrue();
        done["correctCount"]!.GetValue<int>().Should().Be(20);
        done["questions"]!.AsArray().Should().AllSatisfy(q => q!["correction"]!["isCorrect"]!.GetValue<bool>().Should().BeTrue());

        (await WaitForAsync(learnerId, p => p["belt"]!.GetValue<string>() == "Yellow"))
            .Should().BeTrue("the passed exam gives the yellow belt");
        (await NextGradeAsync(learnerId))["grade"]!.GetValue<string>().Should().Be("Green");
    }

    // This learner's answers, not a count of the whole database: an event of the previous test may still be on its way.
    private async Task WaitForAnswersAsync(Guid learnerId, int answers) =>
        (await WaitForAsync(learnerId, p => p["themes"]!.AsArray().Sum(t => t!["answered"]!.GetValue<int>()) == answers))
            .Should().BeTrue("{0} answers should reach Progression", answers);

    private async Task<bool> WaitForAsync(Guid learnerId, Func<JsonNode, bool> reached)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        while (true)
        {
            JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
            if (reached(progress))
            {
                return true;
            }

            if (DateTime.UtcNow > deadline)
            {
                return false;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500));
        }
    }

    private static JsonNode Family(JsonNode grade, string family) =>
        grade["families"]!.AsArray().Single(f => f!["family"]!.GetValue<string>() == family)!;

    private async Task<JsonNode> NextGradeAsync(Guid learnerId)
    {
        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        return progress["grades"]!.AsArray().Single(g => g!["state"]!.GetValue<string>() == "Next")!;
    }

    // A kata of 5 questions per theme, at its level, every answer right.
    private async Task PlayRightAsync(Guid learnerId, IEnumerable<(string Theme, string Level)> katas)
    {
        foreach ((string theme, string level) in katas)
        {
            HttpResponseMessage started = await Client.PostAsJsonAsync(
                "api/katas",
                new { themeCode = theme, questionCount = 5, level, learnerId });
            started.StatusCode.Should().Be(HttpStatusCode.Created);
            Uri kata = started.Headers.Location!;

            for (int i = 0; i < 5; i++)
            {
                string questionId = (await Client.GetFromJsonAsync<JsonNode>(kata))!["nextQuestion"]!["id"]!.GetValue<string>();
                HttpResponseMessage answered = await Client.PostAsJsonAsync(
                    $"{kata}/answers",
                    new { questionId, selectedKeys = await CorrectKeysAsync(questionId) });
                answered.StatusCode.Should().Be(HttpStatusCode.OK);
            }
        }
    }

    private async Task<string[]> CorrectKeysAsync(string questionId)
    {
        SessionsDb.ChangeTracker.Clear();
        return [.. (await SessionsDb.Set<SessionQuestion>().SingleAsync(q => q.Id == questionId)).CorrectKeys];
    }

    private async Task LoadBankAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);
        await ShouldReachAsync("progression.questions", QuestionsInBank);
    }
}
