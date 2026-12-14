using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Sessions.Application.Exams.CloseExpiredExams;
using DotDojo.Modules.Sessions.Domain.Grades;
using DotDojo.Modules.Sessions.Domain.Katas;
using DotDojo.Modules.Sessions.Domain.Questions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Exams;

/// <summary>
/// A grade exam over HTTP, the only kind of exam (ADR 0011): answers kept hidden, changed, corrected at the end; for the
/// black belt, the server keeps the time.
/// </summary>
public sealed class ExamFlowTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Theme = "dotnet.efcore";

    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    [Fact]
    public async Task Exam_Should_HideTheCorrection_UntilTheEnd_ThenReportToProgression()
    {
        await LoadBankAsync();
        var learnerId = Guid.NewGuid();

        HttpResponseMessage started = await Client.PostAsJsonAsync("api/grade-exams", new { learnerId, grade = "Yellow" });
        started.StatusCode.Should().Be(HttpStatusCode.Created);
        Uri exam = started.Headers.Location!;

        JsonNode running = (await Client.GetFromJsonAsync<JsonNode>(exam))!;
        running["remainingSeconds"].Should().BeNull("below the black belt, an exam has no clock");
        JsonArray questions = running["questions"]!.AsArray();
        questions.Should().HaveCount(20);
        questions.Should().AllSatisfy(q => q!["correction"].Should().BeNull("an exam is corrected at the end"));
        questions.Should().AllSatisfy(q => q!["themeCode"]!.GetValue<string>().Should().NotBeNullOrEmpty("the result is detailed by family"));
        running["correctCount"].Should().BeNull();
        foreach (JsonNode? question in questions)
        {
            // How many answers each question expects, never which ones.
            string id = question!["id"]!.GetValue<string>();
            question["answerCount"]!.GetValue<int>().Should().Be((await CorrectKeysAsync(id)).Length);
            question.ToJsonString().Should().NotContain("correctKeys");
        }

        string first = questions[0]!["id"]!.GetValue<string>();
        string second = questions[1]!["id"]!.GetValue<string>();
        (await PutAsync(exam, first, await WrongKeysAsync(first))).Should().Be(HttpStatusCode.NoContent);
        (await PutAsync(exam, first, await CorrectKeysAsync(first))).Should().Be(HttpStatusCode.NoContent);
        (await PutAsync(exam, second, await WrongKeysAsync(second))).Should().Be(HttpStatusCode.NoContent);

        (await Client.GetAsync(new Uri($"api/katas/{exam.Segments[^1]}", UriKind.Relative))).StatusCode
            .Should().Be(HttpStatusCode.NotFound, "the kata path must not judge the answers of a running exam");

        (await Client.PostAsync(new Uri($"{exam}/finish"), null)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        JsonNode done = (await Client.GetFromJsonAsync<JsonNode>(exam))!;
        done["isCompleted"]!.GetValue<bool>().Should().BeTrue();
        done["correctCount"]!.GetValue<int>().Should().Be(1, "first changed to right, second wrong, the others unanswered");
        done["passed"]!.GetValue<bool>().Should().BeFalse();
        done["questions"]![0]!["correction"]!["isCorrect"]!.GetValue<bool>().Should().BeTrue();
        done["questions"]![2]!["correction"]!["correctKeys"]!.AsArray().Should().NotBeEmpty();

        (await PutAsync(exam, first, await CorrectKeysAsync(first))).Should().Be(HttpStatusCode.Conflict);

        (await WaitForCountAsync("progression.answers", 2)).Should().Be(2, "only the final answers are reported");
        (await WaitForCountAsync("progression.grades", 1)).Should().Be(1);
    }

    [Fact]
    public async Task ExpiredExam_Should_RefuseAnswers_AndBeClosedByTheJob()
    {
        await LoadBankAsync();
        string questionId = (await SessionsDb.Set<SessionQuestion>().FirstAsync(q => q.ThemeCode == Theme)).Id;

        // A black belt exam started two hours ago, 90 seconds for its one question: its time is up, nobody finished it.
        QuizSession old = QuizSession.StartGradeExam(
            GradeExams.For(Grade.Black)!,
            [new DrawnQuestion(questionId, Theme)],
            DateTime.UtcNow.AddHours(-2),
            Guid.NewGuid()).Value;
        SessionsDb.Add(old);
        await SessionsDb.SaveChangesAsync();
        var exam = new Uri($"api/exams/{old.Id}", UriKind.Relative);

        (await PutAsync(exam, questionId, await CorrectKeysAsync(questionId))).Should().Be(HttpStatusCode.Conflict);
        (await Client.GetFromJsonAsync<JsonNode>(exam))!["remainingSeconds"]!.GetValue<int>().Should().Be(0);

        Result<int> closed = await Sender.Send(new CloseExpiredExamsCommand());

        closed.Value.Should().Be(1);
        JsonNode done = (await Client.GetFromJsonAsync<JsonNode>(exam))!;
        done["isCompleted"]!.GetValue<bool>().Should().BeTrue();
        done["correctCount"]!.GetValue<int>().Should().Be(0);
        (await Sender.Send(new CloseExpiredExamsCommand())).Value.Should().Be(0, "it is closed once");
    }

    private async Task<HttpStatusCode> PutAsync(Uri exam, string questionId, string[] keys)
    {
        HttpResponseMessage response = await Client.PutAsJsonAsync($"{exam}/answers/{questionId}", new { selectedKeys = keys });
        return response.StatusCode;
    }

    private async Task<string[]> CorrectKeysAsync(string questionId) => [.. (await QuestionAsync(questionId)).CorrectKeys];

    private async Task<string[]> WrongKeysAsync(string questionId)
    {
        SessionQuestion question = await QuestionAsync(questionId);
        return [question.Options.Select(o => o.Key).First(k => !question.CorrectKeys.Contains(k))];
    }

    private async Task<SessionQuestion> QuestionAsync(string questionId)
    {
        SessionsDb.ChangeTracker.Clear();
        return await SessionsDb.Set<SessionQuestion>().SingleAsync(q => q.Id == questionId);
    }

    private async Task LoadBankAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);
    }
}
