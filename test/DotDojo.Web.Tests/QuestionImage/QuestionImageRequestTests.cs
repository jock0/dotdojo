using DotDojo.Web.Api;
using DotDojo.Web.QuestionImage;
using FluentAssertions;

namespace DotDojo.Web.Tests.QuestionImage;

/// <summary>
/// The parameters of the image address: defaults, refusals (a 400 with its message), the bounds of the date, and
/// the time the image stays in cache.
/// </summary>
public sealed class QuestionImageRequestTests
{
    private static readonly DateOnly Today = new(2026, 12, 15);

    private static readonly TimeZoneInfo Brussels = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    [Fact]
    public void Parse_Should_TakeTheDefaults_WhenNothingIsGiven()
    {
        ApiResult<QuestionImageRequest> parsed = QuestionImageRequest.Parse(null, null, null, Today);

        parsed.IsSuccess.Should().BeTrue();
        parsed.Value.Should().Be(new QuestionImageRequest(Today, "fr", QuestionImageFormat.Landscape));
    }

    [Theory]
    [InlineData("en", "carre", "2026-12-20", 1080, 1080)]
    [InlineData("fr", "paysage", "2026-12-13", 1200, 627)]
    [InlineData("fr", "paysage", "2027-02-13", 1200, 627)]
    public void Parse_Should_Accept_TheLanguagesFormatsAndDaysAllowed(string lang, string format, string date, int width, int height)
    {
        ApiResult<QuestionImageRequest> parsed = QuestionImageRequest.Parse(lang, format, date, Today);

        parsed.IsSuccess.Should().BeTrue();
        parsed.Value!.Language.Should().Be(lang);
        parsed.Value.Day.Should().Be(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture));
        (parsed.Value.Format.Width, parsed.Value.Format.Height).Should().Be((width, height));
    }

    [Theory]
    [InlineData("de", null, null, "lang")]
    [InlineData("FR", null, null, "lang")]
    [InlineData("", null, null, "lang")]
    [InlineData(null, "portrait", null, "format")]
    [InlineData(null, "", null, "format")]
    [InlineData(null, null, "15/12/2026", "date")]
    [InlineData(null, null, "2026-02-30", "date")]
    [InlineData(null, null, "2026-12-15T00:00", "date")]
    [InlineData(null, null, "2026-12-12", "2026-12-13")]
    [InlineData(null, null, "2027-02-14", "2027-02-13")]
    public void Parse_Should_Refuse_AWrongParameter(string? lang, string? format, string? date, string message)
    {
        ApiResult<QuestionImageRequest> parsed = QuestionImageRequest.Parse(lang, format, date, Today);

        parsed.IsSuccess.Should().BeFalse();
        parsed.Error.Should().Contain(message);
    }

    [Theory]
    // Winter, 11:00 in Brussels: until midnight in Brussels, 23:00 UTC.
    [InlineData("2026-12-15T10:00:00Z", "2026-12-15", "2026-12-15T23:00:00Z")]
    // 00:30 in Brussels, still the 15th in UTC: the question of the 15th until midnight UTC, when the widget changes.
    [InlineData("2026-12-15T23:30:00Z", "2026-12-15", "2026-12-16T00:00:00Z")]
    // Summer: midnight in Brussels is 22:00 UTC.
    [InlineData("2027-07-01T10:00:00Z", "2027-07-01", "2027-07-01T22:00:00Z")]
    // A day ahead, prepared for a post: the same rule as today.
    [InlineData("2026-12-15T10:00:00Z", "2026-12-20", "2026-12-15T23:00:00Z")]
    // A past day: one day.
    [InlineData("2026-12-15T10:00:00Z", "2026-12-14", "2026-12-16T10:00:00Z")]
    public void ExpiresAt_Should_StopAtMidnightInBrussels_ForTodayAndLater(string now, string day, string expected)
    {
        var request = new QuestionImageRequest(
            DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture),
            "fr",
            QuestionImageFormat.Landscape);

        DateTimeOffset expires = request.ExpiresAt(
            DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture),
            Brussels);

        expires.Should().Be(DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void FileName_Should_SayTheDayTheLanguageAndTheFormat()
    {
        new QuestionImageRequest(Today, "en", QuestionImageFormat.Square).FileName
            .Should().Be("dotdojo-question-du-jour-2026-12-15-en-carre.png");
    }
}
