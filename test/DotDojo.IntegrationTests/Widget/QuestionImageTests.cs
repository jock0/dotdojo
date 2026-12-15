using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Web;
using DotDojo.Web.Api;
using DotDojo.Web.QuestionImage;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotDojo.IntegrationTests.Widget;

/// <summary>
/// The image of the question of the day for LinkedIn: a PNG of the format asked, 400 on a wrong parameter, the
/// question of the widget for that day, and never its right answers or its explanation.
/// </summary>
public sealed class QuestionImageTests : BaseIntegrationTest
{
    private const string Path = "question-du-jour/image";

    private readonly IServiceProvider _services;

    public QuestionImageTests(IntegrationTestWebAppFactory factory)
        : base(factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        _services = factory.Services;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Theory]
    [InlineData("", 1200, 627)]
    [InlineData("?lang=en&format=paysage", 1200, 627)]
    [InlineData("?lang=fr&format=carre", 1080, 1080)]
    public async Task Image_Should_BeAPng_OfTheFormatAsked(string query, int width, int height)
    {
        await ImportAsync();

        HttpResponseMessage response = await Client.GetAsync($"{Path}{query}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("image/png");
        byte[] png = await response.Content.ReadAsByteArrayAsync();
        png.AsSpan(1, 3).ToArray().Should().Equal("PNG"u8.ToArray());
        BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)).Should().Be(width);
        BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)).Should().Be(height);

        // Today: until midnight (Brussels) at the latest, less than a day.
        response.Headers.CacheControl!.Public.Should().BeTrue();
        response.Headers.CacheControl.MaxAge.Should().BeGreaterThan(TimeSpan.Zero).And.BeLessThanOrEqualTo(TimeSpan.FromDays(1));
    }

    public static TheoryData<string> WrongQueries()
    {
        var queries = new TheoryData<string>();
        foreach (string query in new[]
        {
            "?lang=de",
            "?lang=EN",
            "?format=portrait",
            "?date=2026-02-30",
            "?date=15-12-2026",
            string.Create(CultureInfo.InvariantCulture, $"?date={QuestionImageRequest.FirstDay.AddDays(-1):yyyy-MM-dd}"),
            string.Create(CultureInfo.InvariantCulture, $"?date={Today.AddDays(QuestionImageRequest.DaysAhead + 1):yyyy-MM-dd}")
        })
        {
            queries.Add(query);
        }

        return queries;
    }

    [Theory]
    [MemberData(nameof(WrongQueries))]
    public async Task Image_Should_Refuse_AWrongParameter(string query)
    {
        await ImportAsync();

        HttpResponseMessage response = await Client.GetAsync($"{Path}{query}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }

    [Fact]
    public async Task Image_Should_DrawTheQuestionOfTheWidget_WithoutItsAnswersNorItsExplanation()
    {
        await ImportAsync();
        DateOnly day = Today.AddDays(3);
        Result<QuestionOfTheDayResponse> widget = await Sender.Send(new GetQuestionOfTheDayQuery(day));
        QuestionOfTheDayResponse question = widget.Value;

        using IServiceScope scope = _services.CreateScope();
        QuestionView view = (await scope.ServiceProvider.GetRequiredService<IDojoApi>().GetQuestionOfTheDayAsync(day))!;
        string site = scope.ServiceProvider.GetRequiredService<IOptions<PublicSite>>().Value.Address;
        site.Should().Be("dotdojo.maconsult.ltd", "the image names the public site, not the address of the test server");

        // The same question as the widget that day, its options in the same order; the count of right answers only.
        view.Id.Should().Be(question.Id);
        view.Options.Select(o => o.Key).Should().Equal(question.Options.Select(o => o.Key));
        view.AnswerCount.Should().Be(question.CorrectKeys.Count);

        var layout = QuestionCardLayout.Compute(QuestionImageContent.From(view, "fr", site), QuestionImageFormat.Landscape);
        string drawn = string.Join(' ', layout.Texts);
        string explanation = question.Explanation.In("fr");
        drawn.Should().NotContain(explanation[..Math.Min(40, explanation.Length)], "the explanation comes after the answer");
        layout.Options.Should().HaveCount(question.Options.Count);

        // The image served is exactly this layout drawn: nothing else reaches it.
        byte[] served = await Client.GetByteArrayAsync(
            string.Create(CultureInfo.InvariantCulture, $"{Path}?lang=fr&format=paysage&date={day:yyyy-MM-dd}"));
        served.Should().Equal(QuestionImageRenderer.Render(layout));
    }

    [Fact]
    public async Task Landscape_Should_RecommendTheSquare_OnlyForAStatementBelowTheReadableSize()
    {
        await ImportAsync();

        // Every image that can be asked for in landscape, with the size its statement takes.
        var images = new List<(DateOnly Day, string Language, float Size)>();
        using IServiceScope scope = _services.CreateScope();
        IDojoApi api = scope.ServiceProvider.GetRequiredService<IDojoApi>();
        for (DateOnly day = QuestionImageRequest.FirstDay; day <= Today.AddDays(QuestionImageRequest.DaysAhead); day = day.AddDays(1))
        {
            QuestionView view = (await api.GetQuestionOfTheDayAsync(day))!;
            foreach (string language in new[] { Languages.French, Languages.English })
            {
                var layout = QuestionCardLayout.Compute(QuestionImageContent.From(view, language, "dotdojo.maconsult.ltd"), QuestionImageFormat.Landscape);
                images.Add((day, language, layout.Statement.Size));
            }
        }

        (DateOnly roomyDay, string roomyLanguage, _) = images.MaxBy(i => i.Size);
        HttpResponseMessage plain = await Client.GetAsync(ImagePath(roomyDay, roomyLanguage, "paysage"));
        plain.StatusCode.Should().Be(HttpStatusCode.OK);
        plain.Headers.Contains(QuestionImageEndpoint.HintHeader).Should().BeFalse();

        // Only a few questions of the bank go below 22 px (7 of 1244 statements on 15/12/2026): the days open to the
        // image may have none, and the layout tests check them on the whole bank.
        (DateOnly tightDay, string tightLanguage, float tightSize) = images.MinBy(i => i.Size);
        if (tightSize < 22)
        {
            HttpResponseMessage hinted = await Client.GetAsync(ImagePath(tightDay, tightLanguage, "paysage"));
            hinted.StatusCode.Should().Be(HttpStatusCode.OK, "the landscape image is served all the same");
            hinted.Headers.GetValues(QuestionImageEndpoint.HintHeader).Should().Equal("carre-recommande");

            // From the memory cache, the second time: the hint stays.
            (await Client.GetAsync(ImagePath(tightDay, tightLanguage, "paysage"))).Headers.GetValues(QuestionImageEndpoint.HintHeader)
                .Should().Equal("carre-recommande");
            (await Client.GetAsync(ImagePath(tightDay, tightLanguage, "carre"))).Headers.Contains(QuestionImageEndpoint.HintHeader)
                .Should().BeFalse();
        }
    }

    [Fact]
    public async Task Image_Should_StayInCacheADay_ForAPastDay()
    {
        await ImportAsync();

        HttpResponseMessage response = await Client.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"{Path}?date={QuestionImageRequest.FirstDay:yyyy-MM-dd}"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.MaxAge.Should().BeCloseTo(TimeSpan.FromDays(1), TimeSpan.FromMinutes(1));
    }

    private static string ImagePath(DateOnly day, string language, string format) =>
        string.Create(CultureInfo.InvariantCulture, $"{Path}?lang={language}&format={format}&date={day:yyyy-MM-dd}");

    private async Task ImportAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
    }
}
