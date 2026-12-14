using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.Common.Presentation.Endpoints;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using DotDojo.Web.Browser;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Katas;

/// <summary>
/// Mode Dojo and free mode (ADR 0011), checked on the server: a counted kata stays within the levels of the belt; in
/// free mode nothing is recorded, the grade exam is refused, and going back to Dojo mode takes nothing back.
/// </summary>
public sealed class ModeTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    // EF Core holds junior, medior and senior questions.
    private const string Theme = "dotnet.efcore";

    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    [Fact]
    public void Cookie_Should_BeTheSameForTheSiteAndTheApi()
    {
        SiteMode.CookieName.Should().Be(FreeMode.CookieName);
        SiteMode.Free.Should().Be(FreeMode.Value);
    }

    [Fact]
    public async Task DojoMode_Should_RefuseASeniorKata_ToAWhiteBelt()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        HttpResponseMessage senior = await Client.PostAsJsonAsync(
            "api/katas",
            new { themeCode = Theme, questionCount = 5, level = "Senior", learnerId });

        senior.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await senior.Content.ReadAsStringAsync()).Should().Contain("Katas.LevelLocked");

        // Every level at once: only the open ones are drawn, junior and medior.
        HttpResponseMessage all = await Client.PostAsJsonAsync(
            "api/katas",
            new { themeCode = Theme, questionCount = 10, learnerId });
        all.StatusCode.Should().Be(HttpStatusCode.Created);
        SessionsDb.ChangeTracker.Clear();
        Guid kataId = (await all.Content.ReadFromJsonAsync<JsonNode>())!["id"]!.GetValue<Guid>();
        string[] drawn = [.. (await SessionsDb.Set<QuizSession>().SingleAsync(s => s.Id == kataId)).QuestionIds];
        (await SessionsDb.Set<SessionQuestion>().Where(q => drawn.Contains(q.Id)).Select(q => q.Level).Distinct().ToListAsync())
            .Should().OnlyContain(level => level == "Junior" || level == "Medior");
    }

    [Fact]
    public async Task FreeMode_Should_RecordNothing_AndRefuseTheExam()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        // Free mode opens the senior level, even to a white belt, and the kata says it is not counted.
        Uri kata = await PlayRightAsync(learnerId, "Senior", free: true);
        (await Client.GetFromJsonAsync<JsonNode>(kata))!["counted"]!.GetValue<bool>().Should().BeFalse();

        // The learner id sent was dropped: the session, and so its events, belong to no one.
        SessionsDb.ChangeTracker.Clear();
        Guid kataId = Guid.Parse(kata.Segments[^1]);
        (await SessionsDb.Set<QuizSession>().SingleAsync(s => s.Id == kataId)).LearnerId.Should().BeNull();
        await WaitForEventsAsync();

        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        Answered(progress).Should().Be(0);
        progress["katasCompleted"]!.GetValue<int>().Should().Be(0);

        using HttpRequestMessage exam = new(HttpMethod.Post, "api/grade-exams")
        {
            Content = JsonContent.Create(new { learnerId, grade = "Yellow" })
        };
        exam.Headers.Add("Cookie", $"{FreeMode.CookieName}={FreeMode.Value}");
        HttpResponseMessage refused = await Client.SendAsync(exam);

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await refused.Content.ReadAsStringAsync()).Should().Contain("Grades.FreeMode");
    }

    [Fact]
    public async Task BackToDojoMode_Should_NotTakeBackTheFreeAnswers()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        await PlayRightAsync(learnerId, "Medior", free: true);
        await PlayRightAsync(learnerId, "Medior", free: false);

        // The Dojo kata reaches Progression; once every event is handled, it is still the only one: 5 answers, 1 kata.
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);
        JsonNode progress;
        do
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        }
        while (progress["katasCompleted"]!.GetValue<int>() == 0 && DateTime.UtcNow < deadline);

        await WaitForEventsAsync();
        progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        Answered(progress).Should().Be(5);
        progress["katasCompleted"]!.GetValue<int>().Should().Be(1);
    }

    private static int Answered(JsonNode progress) =>
        progress["themes"]!.AsArray().Sum(t => t!["answered"]!.GetValue<int>());

    // A kata of 5 questions, every answer right, with the learner id in the request: in free mode the cookie wins.
    private async Task<Uri> PlayRightAsync(Guid learnerId, string level, bool free)
    {
        using HttpRequestMessage start = new(HttpMethod.Post, "api/katas")
        {
            Content = JsonContent.Create(new { themeCode = Theme, questionCount = 5, level, learnerId })
        };
        if (free)
        {
            start.Headers.Add("Cookie", $"{FreeMode.CookieName}={FreeMode.Value}");
        }

        HttpResponseMessage started = await Client.SendAsync(start);
        started.StatusCode.Should().Be(HttpStatusCode.Created);
        Uri kata = started.Headers.Location!;

        for (int i = 0; i < 5; i++)
        {
            string questionId = (await Client.GetFromJsonAsync<JsonNode>(kata))!["nextQuestion"]!["id"]!.GetValue<string>();
            SessionsDb.ChangeTracker.Clear();
            string[] keys = [.. (await SessionsDb.Set<SessionQuestion>().SingleAsync(q => q.Id == questionId)).CorrectKeys];
            (await Client.PostAsJsonAsync($"{kata}/answers", new { questionId, selectedKeys = keys }))
                .StatusCode.Should().Be(HttpStatusCode.OK);
        }

        return kata;
    }

    // Every event of the katas has left Sessions and been handled by Progression.
    private async Task WaitForEventsAsync()
    {
        await ShouldReachAsync("sessions.outbox_pending", 0);
        await ShouldReachAsync("progression.inbox_pending", 0);
    }

    private async Task LoadBankAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);
        await ShouldReachAsync("progression.questions", QuestionsInBank);
    }
}
