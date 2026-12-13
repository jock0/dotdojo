using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Sessions.Domain.Questions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Progression;

/// <summary>
/// A learner plays katas with an anonymous id; Progression receives the answers from Sessions and computes
/// scores, readiness and the questions to review with Dapper.
/// </summary>
public sealed class ProgressionFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Theme = "dotnet.efcore";

    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    [Fact]
    public async Task Progress_Should_FollowTheAnswersOfALearner()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        // First kata: 2 right, 1 wrong. Second kata: the wrong one is answered right this time.
        (string Id, bool Correct)[] first = await PlayKataAsync(learnerId, 3, answerWrongAt: 2);
        string missed = first[2].Id;
        await PlayKataAsync(learnerId, 1, answerWrongAt: null, onlyQuestion: missed);

        (await WaitForCountAsync("progression.katas", 2)).Should().Be(2);
        (await WaitForCountAsync("progression.answers", 4)).Should().Be(4);
        (await CountAsync("progression.inbox_failed")).Should().Be(0);

        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;

        progress["katasCompleted"]!.GetValue<int>().Should().Be(2);
        JsonNode theme = progress["themes"]!.AsArray().Single()!;
        theme["themeCode"]!.GetValue<string>().Should().Be(Theme);
        theme["answered"]!.GetValue<int>().Should().Be(4);
        theme["correct"]!.GetValue<int>().Should().Be(3);
        theme["readinessPercent"]!.GetValue<int>().Should().Be(75);
        progress["toReview"]!.AsArray().Should().BeEmpty("the missed question was answered right afterwards");
    }

    [Fact]
    public async Task Progress_Should_ListTheQuestionsToReview()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        (string Id, bool Correct)[] answers = await PlayKataAsync(learnerId, 3, answerWrongAt: 0);

        await ShouldReachAsync("progression.answers", 3);
        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;

        progress["toReview"]!.AsArray().Select(q => q!["questionId"]!.GetValue<string>())
            .Should().Equal(answers[0].Id);
    }

    [Fact]
    public async Task Kata_WithoutLearnerId_Should_KeepNoProgression()
    {
        await LoadBankAsync();

        await PlayKataAsync(learnerId: null, 2, answerWrongAt: null);

        (await WaitForCountAsync("progression.inbox_pending", 0)).Should().Be(0);
        (await CountAsync("progression.answers")).Should().Be(0);
        (await CountAsync("progression.katas")).Should().Be(0);
    }

    [Fact]
    public async Task Progress_Should_BeEmpty_ForAnUnknownLearner()
    {
        HttpResponseMessage response = await Client.GetAsync($"api/learners/{Guid.NewGuid()}/progress");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        JsonNode progress = (await response.Content.ReadFromJsonAsync<JsonNode>())!;
        progress["themes"]!.AsArray().Should().BeEmpty();
        progress["katasCompleted"]!.GetValue<int>().Should().Be(0);
    }

    [Fact]
    public async Task Bank_Should_ReachSessionsAndProgression()
    {
        // Two modules consume QuestionPublished: each needs its own queue, or they would share the messages.
        await LoadBankAsync();

        (await CountAsync("sessions.questions")).Should().Be(QuestionsInBank);
        (await CountAsync("progression.questions")).Should().Be(QuestionsInBank);
    }

    [Fact]
    public async Task Mastery_Should_FollowThePointsMastered()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        (string Id, bool Correct)[] answers = await PlayKataAsync(learnerId, 3, answerWrongAt: 2);
        await ShouldReachAsync("progression.answers", 3);

        // Points of the theme from the bank file itself: junior 1, medior 2, senior 3, expert 4.
        var points = EfCoreFile.ToDictionary(
            q => q!["id"]!.GetValue<string>(),
            q => LevelPoints[q!["level"]!.GetValue<string>()]);
        int mastered = answers.Where(a => a.Correct).Sum(a => points[a.Id]);
        int expected = mastered * 100 / points.Values.Sum();

        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        JsonNode theme = progress["themes"]!.AsArray().Single()!;

        theme["masteredPercent"]!.GetValue<int>().Should().Be(expected);
        theme["masteredQuestions"]!.GetValue<int>().Should().Be(answers.Count(a => a.Correct), "N questions mastered out of M");
        theme["questions"]!.GetValue<int>().Should().Be(EfCoreFile.Count);
        JsonNode data = progress["families"]!.AsArray().Single(f => f!["family"]!.GetValue<string>() == "Data")!;
        data["masteredQuestions"]!.GetValue<int>().Should().Be(answers.Count(a => a.Correct));
        progress["belt"]!.GetValue<string>().Should().Be("White", "katas have no effect on the belt (ADR 0011)");
    }

    private static readonly JsonArray EfCoreFile = PublishedQuestions(Theme);

    private static readonly Dictionary<string, int> LevelPoints = new(StringComparer.Ordinal)
    {
        ["junior"] = 1,
        ["medior"] = 2,
        ["senior"] = 3,
        ["expert"] = 4
    };

    private async Task LoadBankAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
        (await WaitForCountAsync("sessions.questions", QuestionsInBank)).Should().Be(QuestionsInBank);
        (await WaitForCountAsync("progression.questions", QuestionsInBank)).Should().Be(QuestionsInBank);
    }

    /// <summary>
    /// Plays a whole kata over HTTP and returns the questions in the order they were asked. With
    /// <paramref name="onlyQuestion"/>, the kata is retried until it draws that question (a one-question kata).
    /// </summary>
    private async Task<(string Id, bool Correct)[]> PlayKataAsync(
        Guid? learnerId,
        int count,
        int? answerWrongAt,
        string? onlyQuestion = null)
    {
        Uri kata;
        int attempts = 0;
        do
        {
            HttpResponseMessage started = await Client.PostAsJsonAsync(
                "api/katas",
                new { themeCode = Theme, questionCount = count, learnerId });
            started.StatusCode.Should().Be(HttpStatusCode.Created);
            kata = started.Headers.Location!;
            attempts++.Should().BeLessThan(1000, "the theme holds a few dozen questions; the draw must reach the one wanted");
        }
        while (onlyQuestion is not null && await NextQuestionIdAsync(kata) != onlyQuestion);

        List<(string, bool)> played = [];
        for (int i = 0; i < count; i++)
        {
            string questionId = (await NextQuestionIdAsync(kata))!;
            SessionsDb.ChangeTracker.Clear();
            SessionQuestion question = await SessionsDb.Set<SessionQuestion>().SingleAsync(q => q.Id == questionId);

            bool answerRight = i != answerWrongAt;
            string[] keys = answerRight
                ? [.. question.CorrectKeys]
                : [question.Options.Select(o => o.Key).First(k => !question.CorrectKeys.Contains(k))];

            HttpResponseMessage answered = await Client.PostAsJsonAsync(
                $"{kata}/answers",
                new { questionId, selectedKeys = keys });
            answered.StatusCode.Should().Be(HttpStatusCode.OK);
            played.Add((questionId, answerRight));
        }

        return [.. played];
    }

    private async Task<string?> NextQuestionIdAsync(Uri kata)
    {
        JsonNode state = (await Client.GetFromJsonAsync<JsonNode>(kata))!;
        return state["nextQuestion"]?["id"]?.GetValue<string>();
    }
}
