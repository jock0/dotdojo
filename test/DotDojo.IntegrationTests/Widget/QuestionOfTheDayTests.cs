using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using FluentAssertions;

namespace DotDojo.IntegrationTests.Widget;

/// <summary>The public endpoint of the widget: one question a day for everyone, its correction, and the CORS rule.</summary>
public sealed class QuestionOfTheDayTests(IntegrationTestWebAppFactory factory) : BaseIntegrationTest(factory)
{
    private const string Path = "api/widget/question-of-the-day";

    [Fact]
    public async Task QuestionOfTheDay_Should_BeTheSameAllDay_WithItsCorrection()
    {
        await ImportAsync();

        JsonNode first = (await Client.GetFromJsonAsync<JsonNode>($"{Path}?lang=fr"))!;
        JsonNode again = (await Client.GetFromJsonAsync<JsonNode>($"{Path}?lang=fr"))!;

        again["id"]!.GetValue<string>().Should().Be(first["id"]!.GetValue<string>());
        first["day"]!.GetValue<string>().Should().Be(DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        first["options"]!.AsArray().Should().HaveCountGreaterThan(1);
        first["correctKeys"]!.AsArray().Should().NotBeEmpty("the widget corrects the answer on the host page");
        first["explanation"]!.GetValue<string>().Should().NotBeEmpty();
    }

    [Fact]
    public async Task QuestionOfTheDay_Should_SpeakTheLanguageAsked()
    {
        await ImportAsync();

        JsonNode french = (await Client.GetFromJsonAsync<JsonNode>($"{Path}?lang=fr"))!;
        JsonNode english = (await Client.GetFromJsonAsync<JsonNode>($"{Path}?lang=en"))!;

        english["id"]!.GetValue<string>().Should().Be(french["id"]!.GetValue<string>());
        english["language"]!.GetValue<string>().Should().Be("en");
        french["language"]!.GetValue<string>().Should().Be("fr");
        english["statement"]!.GetValue<string>().Should().NotBe(french["statement"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("https://maconsult.ltd", true)]
    [InlineData("https://someone-else.example", false)]
    public async Task QuestionOfTheDay_Should_AnswerCrossOrigin_OnlyToTheAllowedSites(string origin, bool allowed)
    {
        await ImportAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Path}?lang=fr");
        request.Headers.Add("Origin", origin);

        HttpResponseMessage response = await Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.TryGetValues("Access-Control-Allow-Origin", out IEnumerable<string>? values).Should().Be(allowed);
        if (allowed)
        {
            values.Should().Equal(origin);
        }
    }

    [Theory]
    [InlineData("/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js", false)]
    [InlineData("/widget/a/dotdojo-question-du-jour.js", true)]
    [InlineData("/widget/a/_framework/blazor.webassembly.js", true)]
    public async Task WidgetFiles_Should_BeServed_AndOpenToTheAllowedSites(string path, bool needsCors)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Origin", "https://maconsult.ltd");

        HttpResponseMessage response = await Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        if (needsCors)
        {
            // Variant A fetches its runtime and modules from another site: the browser demands the header.
            response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal("https://maconsult.ltd");
        }
    }

    private async Task ImportAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
    }
}
