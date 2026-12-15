using System.Reflection;
using System.Text.RegularExpressions;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public class PostCommentaryTests
{
    private static readonly Uri Site = new("https://dotdojo.maconsult.ltd");

    private static QuestionOfTheDayCard Card(string themeCode = "dotnet.efcore", string label = "EF Core", string level = "Medior") =>
        new(new byte[] { 1, 2, 3 }, themeCode, label, level, CardFormat.Landscape);

    [Fact]
    public void Compose_Should_WriteTheFrenchPost()
    {
        PostCommentary.Compose(Card(), "fr", Site).Should().Be(
            "Question du jour .NET · EF Core · Medior. Tu as la réponse ? Viens la vérifier : " +
            @"https://dotdojo.maconsult.ltd/question-du-jour?src=linkedin {hashtag|\#|dotnet} {hashtag|\#|csharp}");
    }

    [Fact]
    public void Compose_Should_WriteTheEnglishPost_WithTheEnglishPage()
    {
        PostCommentary.Compose(Card(), "en", Site).Should().Be(
            ".NET question of the day · EF Core · Medior. Got the answer? Come and check it: " +
            @"https://dotdojo.maconsult.ltd/en/question-du-jour?src=linkedin {hashtag|\#|dotnet} {hashtag|\#|csharp}");
    }

    [Fact]
    public void Compose_Should_EscapeAThemeWithReservedCharacters()
    {
        string post = PostCommentary.Compose(Card("dotnet.csharp", "C#"), "fr", Site);

        post.Should().Contain(@" · C\# · ").And.NotContain(" C# ");
    }

    [Fact]
    public void Compose_Should_GiveAScrumQuestion_ScrumHashtags()
    {
        string post = PostCommentary.Compose(Card("scrum.events", "Événements", "Junior"), "fr", Site);

        post.Should().StartWith("Question du jour Scrum · Événements · Junior.")
            .And.EndWith(@"{hashtag|\#|scrum} {hashtag|\#|agile}")
            .And.NotContain("dotnet");
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void Compose_Should_EndWithTheLink_ThenAtMostThreeHashtags(string language)
    {
        string post = PostCommentary.Compose(Card(), language, Site);

        Regex.IsMatch(post, @"\?src=linkedin( \{hashtag\|\\#\|[A-Za-z0-9]+\}){1,3}$").Should().BeTrue(post);
    }

    [Theory]
    [InlineData("dotnet.efcore")]
    [InlineData("dotnet.csharp")]
    [InlineData("scrum.roles")]
    [InlineData("unknown.theme")]
    public void Hashtags_Should_BeAtMostThree(string themeCode)
    {
        PostCommentary.Hashtags(themeCode).Should().NotBeEmpty().And.HaveCountLessThanOrEqualTo(PostCommentary.MaxHashtags);
    }

    [Fact]
    public void Link_Should_FollowThePublicAddress_WithOrWithoutTrailingSlash()
    {
        PostCommentary.Link(new Uri("https://example.org/dojo/"), "fr").Should().Be("https://example.org/dojo/question-du-jour?src=linkedin");
        PostCommentary.Link(new Uri("https://example.org"), "en").Should().Be("https://example.org/en/question-du-jour?src=linkedin");
    }

    [Fact]
    public void AltText_Should_DescribeTheImage_InBothLanguages()
    {
        PostCommentary.AltText(Card(), "fr").Should().Be(
            "Question du jour DotDojo : EF Core, niveau Medior. La question et ses réponses possibles, sans la bonne réponse.");
        PostCommentary.AltText(Card(), "en").Should().Be(
            "DotDojo question of the day: EF Core, Medior level. The question and its options, without the answer.");
    }

    [Fact]
    public void Card_Should_NotCarryTheAnswer_SoThePostCannotGiveIt()
    {
        string[] members = [.. typeof(QuestionOfTheDayCard)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => p.Name)];

        members.Should().BeEquivalentTo("Png", "ThemeCode", "ThemeLabel", "Level", "Format");
    }
}
