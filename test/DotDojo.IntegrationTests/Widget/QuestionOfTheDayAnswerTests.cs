using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Widget;

/// <summary>
/// The anonymous counter of the question of the day (ADR 0012): an answer is counted under its source, the totals
/// follow through their cache, and nothing but the day, the question, the option, the source and the verdict is kept.
/// </summary>
public sealed class QuestionOfTheDayAnswerTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string QuestionPath = "api/widget/question-of-the-day?lang=fr";
    private const string AnswerPath = "api/widget/answer";

    [Fact]
    public async Task Answer_Should_BeCounted_AndGiveTheTallyOfTheDay()
    {
        JsonNode question = await QuestionAsync();
        string right = question["correctKeys"]!.AsArray().Select(k => k!.GetValue<string>()).Order(StringComparer.Ordinal).First();
        string wrong = Keys(question).First(k => !question["correctKeys"]!.AsArray().Any(c => c!.GetValue<string>() == k));

        JsonNode first = await AnswerAsync(question, right, expected: HttpStatusCode.OK);
        JsonNode second = await AnswerAsync(question, wrong, expected: HttpStatusCode.OK);

        first["answers"]!.GetValue<int>().Should().Be(1);
        second["answers"]!.GetValue<int>().Should().Be(2);
        second["questionId"]!.GetValue<string>().Should().Be(question["id"]!.GetValue<string>());
        second["options"]!.AsArray().Select(o => $"{o!["key"]}={o["count"]}")
            .Should().Contain($"{wrong}=1").And.HaveCount(question["options"]!.AsArray().Count);
        second["sources"]!.AsArray().Single()!["source"]!.GetValue<string>().Should().Be("dotdojo.maconsult.ltd");
        if (!question["hasSeveralAnswers"]!.GetValue<bool>())
        {
            second["correct"]!.GetValue<int>().Should().Be(1);
        }

        (await CountedAsync()).Should().Be(2);
    }

    [Fact]
    public async Task Table_Should_KeepNothingButTheDayTheQuestionTheOptionTheSourceAndTheVerdict()
    {
        List<string> columns = await QuestionsDb.Database.SqlQueryRaw<string>(
                """
                SELECT COLUMN_NAME AS [Value] FROM INFORMATION_SCHEMA.COLUMNS
                WHERE TABLE_SCHEMA = 'questions' AND TABLE_NAME = 'question_of_the_day_answers'
                """)
            .ToListAsync();

        columns.Should().BeEquivalentTo("day", "question_id", "source", "channel", "option", "is_correct", "count");
    }

    [Theory]
    [InlineData("https://maconsult.ltd", "maconsult.ltd", true)]
    [InlineData("https://someone-else.example", "autre", false)]
    public async Task Widget_Should_BeCountedUnderItsSite_OnlyWhenTheSiteIsAllowed(string origin, string source, bool allowed)
    {
        JsonNode question = await QuestionAsync();

        HttpResponseMessage response = await PostAsync(question, Keys(question).First(), origin: origin);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("Access-Control-Allow-Origin").Should().Be(allowed);
        (await SourcesAsync()).Should().Equal($"{source}|Widget|1");
    }

    [Theory]
    [InlineData("maconsult.ltd", "maconsult.ltd|Link|1")]
    [InlineData("linkedin", "linkedin|Link|1")]
    [InlineData("nowhere.example", "dotdojo.maconsult.ltd|Page|1")]
    public async Task Page_OpenedFromALink_Should_BeCountedUnderAnAcceptedSource_OrAsThePage(string src, string row)
    {
        JsonNode question = await QuestionAsync();

        HttpResponseMessage response = await PostAsync(question, Keys(question).First(), src: src);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await SourcesAsync()).Should().Equal(row);
    }

    [Fact]
    public async Task Widget_OnAnotherSite_Should_NotChooseItsSource()
    {
        JsonNode question = await QuestionAsync();

        await PostAsync(question, Keys(question).First(), origin: "https://someone-else.example", src: "maconsult.ltd");

        (await SourcesAsync()).Should().Equal("autre|Widget|1");
    }

    [Fact]
    public async Task Answer_Should_BeRefused_ForAnotherQuestion_AnUnknownOption_OrAnOldDay()
    {
        JsonNode question = await QuestionAsync();
        string key = Keys(question).First();
        string today = question["day"]!.GetValue<string>();
        string old = DateOnly.Parse(today, CultureInfo.InvariantCulture).AddDays(-3).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        (await Client.PostAsJsonAsync(AnswerPath, new { questionId = "dotnet.efcore-9999", date = today, option = key }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client.PostAsJsonAsync(AnswerPath, new { questionId = question["id"]!.GetValue<string>(), date = today, option = "Z" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Client.PostAsJsonAsync(AnswerPath, new { questionId = question["id"]!.GetValue<string>(), date = old, option = key }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await CountedAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Preflight_Should_LetAnAllowedSitePostItsAnswer()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, AnswerPath);
        request.Headers.Add("Origin", "https://maconsult.ltd");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        HttpResponseMessage response = await Client.SendAsync(request);

        response.IsSuccessStatusCode.Should().BeTrue();
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal("https://maconsult.ltd");
        response.Headers.GetValues("Access-Control-Allow-Methods").Single().Should().Contain("POST");
    }

    [Fact]
    public async Task Stats_Should_FollowANewAnswer_ThroughTheirCache()
    {
        JsonNode question = await QuestionAsync();
        JsonNode before = (await Client.GetFromJsonAsync<JsonNode>("api/widget/stats?days=7"))!;

        await AnswerAsync(question, Keys(question).First(), expected: HttpStatusCode.OK);
        JsonNode after = (await Client.GetFromJsonAsync<JsonNode>("api/widget/stats?days=7"))!;

        // The question may be yesterday's (cached for an hour around midnight UTC): read the day it was asked.
        string day = question["day"]!.GetValue<string>();
        after["answers"]!.GetValue<int>().Should().Be(before["answers"]!.GetValue<int>() + 1);
        AnswersOn(after, day).Should().Be(AnswersOn(before, day) + 1);
        JsonArray days = after["days"]!.AsArray();
        days.Should().HaveCount(7);
        days[^1]!["day"]!.GetValue<string>().Should().Be(after["today"]!["day"]!.GetValue<string>());
        if (day == after["today"]!["day"]!.GetValue<string>())
        {
            after["today"]!["questionId"]!.GetValue<string>().Should().Be(question["id"]!.GetValue<string>());
            after["today"]!["answers"]!.GetValue<int>().Should().Be(before["today"]!["answers"]!.GetValue<int>() + 1);
        }
        after["sites"]!.GetValue<int>().Should().Be(0, "an answer on the page itself is no external source");
        after["mostMissed"].Should().NotBeNull();
        after.ToJsonString().Should().NotContain("\"options\"", "the detail by answer only comes back to whoever answers");
    }

    [Fact]
    public async Task Page_AfterAnAnswer_Should_ShowInTheCardTheTilesAndTheTable_TheTotalsOfTheStats()
    {
        JsonNode question = await QuestionAsync();
        string key = Keys(question).First();

        // The page and the stats read once before the answers: their totals are cached, as on a visited site.
        await Client.GetStringAsync("/question-du-jour");
        await Client.GetFromJsonAsync<JsonNode>("api/widget/stats?days=7");

        (await PostAsync(question, key)).EnsureSuccessStatusCode();
        (await PostAsync(question, key)).EnsureSuccessStatusCode();
        (await PostAsync(question, key, src: "linkedin")).EnsureSuccessStatusCode();
        (await PostAsync(question, key, origin: "https://maconsult.ltd")).EnsureSuccessStatusCode();
        (await PostAsync(question, key, origin: "https://someone-else.example")).EnsureSuccessStatusCode();

        JsonNode stats = (await Client.GetFromJsonAsync<JsonNode>("api/widget/stats?days=7"))!;
        string html = WebUtility.HtmlDecode(await Client.GetStringAsync("/question-du-jour"));

        // Around midnight UTC the cached question may be yesterday's: its answers then count on another day than today.
        if (question["day"]!.GetValue<string>() == stats["today"]!["day"]!.GetValue<string>())
        {
            // Every answer is today's: the card, the tiles and the table give the same number.
            stats["today"]!["answers"]!.GetValue<int>().Should().Be(5);
            stats["answers"]!.GetValue<int>().Should().Be(5);
            stats["sources"]!.AsArray().Sum(s => s!["answers"]!.GetValue<int>()).Should().Be(5);
            stats["today"]!["sources"]!.AsArray().Sum(s => s!["answers"]!.GetValue<int>()).Should().Be(5);
        }

        // The page served after the answers shows the numbers of GET /api/widget/stats, in each of its parts.
        Number(html, """data-live="today-answers"[^>]*>(?<n>\d+) """).Should().Be(stats["today"]!["answers"]!.GetValue<int>());
        Number(html, """data-tile="answers"[^>]*>(?<n>\d+)<""").Should().Be(stats["answers"]!.GetValue<int>());
        Number(html, """data-tile="sites"[^>]*>(?<n>\d+)<""").Should().Be(stats["sites"]!.GetValue<int>());
        Matches(html, """<span class="count"[^>]*>(?<n>\d+)</span>""")
            .Should().Equal(stats["days"]!.AsArray().Select(d => d!["answers"]!.GetValue<int>().ToString(CultureInfo.InvariantCulture)));
        Matches(html, """<tr data-source="(?<s>[^"]+)" data-channel="(?<c>[^"]+)" data-answers="(?<n>\d+)""", "s", "c", "n")
            .Should().Equal(stats["sources"]!.AsArray().Select(s => $"{s!["source"]}|{s["channel"]}|{s["answers"]}"));
        Matches(html, """<li data-source="(?<s>[^"]+)"[^>]*><span class="site"[^>]*>[^<]*</span><span class="share"[^>]*>(?<n>\d+)<""", "s", "n")
            .Should().Equal(stats["today"]!["sources"]!.AsArray().Select(s => $"{s!["source"]}|{s["answers"]}"));
        stats["sources"]!.AsArray().Select(s => $"{s!["source"]}|{s["channel"]}")
            .Should().Contain("autre|Widget").And.Contain("linkedin|Link").And.Contain("dotdojo.maconsult.ltd|Page");
    }

    [Fact]
    public async Task Page_Should_HandTheSourceOfItsLinkToTheWidget_AndShowTheCounter()
    {
        await QuestionAsync();

        HttpResponseMessage response = await Client.GetAsync("/question-du-jour?src=maconsult.ltd");
        string html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        html.Should().Contain("<dotdojo-question-du-jour lang=\"fr\" source=\"maconsult.ltd\"");
        html.Should().Contain("Qui répond, et d'où").And.Contain("Mets-la sur ton site").And.Contain("_content/DotDojo.Web/question-du-jour.js");
        html.Should().Contain("href=\"question-du-jour\" data-enhance-nav=\"false\"").And.Contain("class=\"active\"");
    }

    private async Task<JsonNode> QuestionAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();

        return (await Client.GetFromJsonAsync<JsonNode>(QuestionPath))!;
    }

    private static IEnumerable<string> Keys(JsonNode question) =>
        question["options"]!.AsArray().Select(o => o!["key"]!.GetValue<string>());

    private async Task<HttpResponseMessage> PostAsync(JsonNode question, string option, string? origin = null, string? src = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, AnswerPath)
        {
            Content = JsonContent.Create(new
            {
                questionId = question["id"]!.GetValue<string>(),
                date = question["day"]!.GetValue<string>(),
                option,
                source = src
            })
        };
        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        return await Client.SendAsync(request);
    }

    private async Task<JsonNode> AnswerAsync(JsonNode question, string option, HttpStatusCode expected)
    {
        HttpResponseMessage response = await PostAsync(question, option);
        response.StatusCode.Should().Be(expected);

        return (await response.Content.ReadFromJsonAsync<JsonNode>())!;
    }

    private async Task<int> CountedAsync() =>
        await QuestionsDb.Database
            .SqlQueryRaw<int>("SELECT COALESCE(SUM([count]), 0) AS [Value] FROM questions.question_of_the_day_answers")
            .SingleAsync();

    private static int Number(string html, string pattern) =>
        int.Parse(Regex.Match(html, pattern).Groups["n"].Value, CultureInfo.InvariantCulture);

    private static List<string> Matches(string html, string pattern, params string[] groups) =>
        [.. Regex.Matches(html, pattern).Select(m => string.Join('|', (groups.Length == 0 ? ["n"] : groups).Select(g => m.Groups[g].Value)))];

    private static int AnswersOn(JsonNode stats, string day) =>
        stats["days"]!.AsArray().Single(d => d!["day"]!.GetValue<string>() == day)!["answers"]!.GetValue<int>();

    // Two days: around midnight UTC the cached question of the day is still yesterday's, and is counted on its day.
    private async Task<List<string>> SourcesAsync()
    {
        JsonNode stats = (await Client.GetFromJsonAsync<JsonNode>("api/widget/stats?days=2"))!;

        return [.. stats["sources"]!.AsArray().Select(s => $"{s!["source"]}|{s["channel"]}|{s["answers"]}")];
    }
}
