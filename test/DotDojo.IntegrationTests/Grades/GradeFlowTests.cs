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
/// A grade exam over HTTP (ADR 0011): drawn from every family with fixed weights, no clock below black, passed or
/// failed by Sessions, the belt kept by Progression, belts in order, a failure retaken after 24 hours only.
/// </summary>
public sealed class GradeFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    [Fact]
    public async Task Yellow_Passed_Should_GiveTheBelt_AndOpenGreen()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        Uri exam = await StartAsync(learnerId, "Yellow");
        JsonNode running = (await Client.GetFromJsonAsync<JsonNode>(exam))!;

        running["grade"]!.GetValue<string>().Should().Be("Yellow");
        running["remainingSeconds"].Should().BeNull("only the black belt exam has a clock");
        JsonArray questions = running["questions"]!.AsArray();
        questions.Should().HaveCount(20);
        questions.Select(q => q!["level"]!.GetValue<string>()).Distinct().Should().BeSubsetOf(["Junior", "Medior"]);
        (await FamiliesAsync(questions)).Should().BeEquivalentTo(new Dictionary<string, int>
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
            (await PutAsync(exam, id, await CorrectKeysAsync(id))).Should().Be(HttpStatusCode.NoContent);
        }

        (await Client.PostAsync(new Uri($"{exam}/finish"), null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.GetFromJsonAsync<JsonNode>(exam))!["passed"]!.GetValue<bool>().Should().BeTrue();

        await ShouldReachAsync("progression.grades", 1);
        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        progress["belt"]!.GetValue<string>().Should().Be("Yellow");
        (await BeltAsync(learnerId)).Should().Be("Yellow", "the sensei of every page reads the belt earned");
        (await BeltAsync(Guid.NewGuid())).Should().Be("White");
        var states = progress["grades"]!.AsArray()
            .ToDictionary(g => g!["grade"]!.GetValue<string>(), g => g!["state"]!.GetValue<string>());
        states["Yellow"].Should().Be("Earned");
        states["Green"].Should().Be("Next");
        states["Brown"].Should().Be("Soon", "the bank of 13/12/2026 lacks expert questions");
        states["Black"].Should().Be("Soon");

        (await StartResponseAsync(learnerId, "Yellow")).Should().Be((HttpStatusCode.Conflict, "Grades.AlreadyEarned"));
    }

    [Fact]
    public async Task Yellow_Failed_Should_KeepWhite_AndWaitFor24Hours()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        Uri exam = await StartAsync(learnerId, "Yellow");
        (await Client.PostAsync(new Uri($"{exam}/finish"), null)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Client.GetFromJsonAsync<JsonNode>(exam))!["passed"]!.GetValue<bool>().Should().BeFalse();

        (await StartResponseAsync(learnerId, "Yellow")).Should().Be((HttpStatusCode.Conflict, "Grades.RetakeTooSoon"));

        await ShouldReachAsync("progression.grades", 1);
        JsonNode progress = (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/progress"))!;
        progress["belt"]!.GetValue<string>().Should().Be("White");
        (await BeltAsync(learnerId)).Should().Be("White", "a failed exam gives no belt");
        JsonNode yellow = progress["grades"]!.AsArray().Single(g => g!["grade"]!.GetValue<string>() == "Yellow")!;
        yellow["state"]!.GetValue<string>().Should().Be("Next");
        yellow["retakeAvailableOnUtc"]!.GetValue<DateTime>().Should().BeAfter(DateTime.UtcNow.AddHours(23));
    }

    [Theory]
    [InlineData("Green", HttpStatusCode.Conflict, "Grades.NotNext")]
    [InlineData("Black", HttpStatusCode.Conflict, "Grades.NotNext")]
    [InlineData("White", HttpStatusCode.BadRequest, "Grades.NoExam")]
    [InlineData("Purple", HttpStatusCode.BadRequest, "Grades.Unknown")]
    public async Task Belts_Should_BeTakenInOrder(string grade, HttpStatusCode status, string error)
    {
        await LoadBankAsync();

        (await StartResponseAsync(Guid.NewGuid(), grade)).Should().Be((status, error));
    }

    [Fact]
    public async Task DraftQuestions_Should_StayOutOfTheDrawnBank()
    {
        // New questions enter in draft and wait for review (ADR 0011): imported, never drawn.
        await LoadBankAsync();
        string[] drafts =
        [
            .. Directory.GetFiles(ContentFolder, "*.json")
                .SelectMany(file => JsonNode.Parse(File.ReadAllText(file))!.AsArray())
                .Where(q => q!["status"]!.GetValue<string>() == "draft")
                .Select(q => q!["id"]!.GetValue<string>())
        ];

        SessionsDb.ChangeTracker.Clear();
        (await SessionsDb.Set<SessionQuestion>().CountAsync(q => drafts.Contains(q.Id))).Should().Be(0);
    }

    [Fact]
    public async Task GradeExam_Should_NeedTheLearnerId()
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync("api/grade-exams", new { grade = "Yellow" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private async Task<string> BeltAsync(Guid learnerId) =>
        (await Client.GetFromJsonAsync<JsonNode>($"api/learners/{learnerId}/belt"))!["belt"]!.GetValue<string>();

    private async Task<Uri> StartAsync(Guid learnerId, string grade)
    {
        HttpResponseMessage started = await Client.PostAsJsonAsync("api/grade-exams", new { learnerId, grade });
        started.StatusCode.Should().Be(HttpStatusCode.Created, await started.Content.ReadAsStringAsync());
        return started.Headers.Location!;
    }

    private async Task<(HttpStatusCode, string?)> StartResponseAsync(Guid learnerId, string grade)
    {
        HttpResponseMessage response = await Client.PostAsJsonAsync("api/grade-exams", new { learnerId, grade });
        JsonNode? problem = response.IsSuccessStatusCode ? null : await response.Content.ReadFromJsonAsync<JsonNode>();
        return (response.StatusCode, problem?["title"]?.GetValue<string>());
    }

    private async Task<Dictionary<string, int>> FamiliesAsync(JsonArray questions)
    {
        string[] ids = [.. questions.Select(q => q!["id"]!.GetValue<string>())];
        SessionsDb.ChangeTracker.Clear();
        List<string> themes = await SessionsDb.Set<SessionQuestion>().Where(q => ids.Contains(q.Id)).Select(q => q.ThemeCode).ToListAsync();
        return themes.GroupBy(t => ThemeFamilies.Of(t).ToString()).ToDictionary(g => g.Key, g => g.Count());
    }

    private async Task<HttpStatusCode> PutAsync(Uri exam, string questionId, string[] keys)
    {
        HttpResponseMessage response = await Client.PutAsJsonAsync($"{exam}/answers/{questionId}", new { selectedKeys = keys });
        return response.StatusCode;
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
