using DotDojo.Modules.Diffusion.Application.LinkedIn;
using FluentAssertions;

namespace DotDojo.Modules.Diffusion.UnitTests.LinkedIn;

public class LittleTextTests
{
    public static TheoryData<char> ReservedCharacters() => new(LittleText.ReservedCharacters.ToCharArray());

    [Theory]
    [MemberData(nameof(ReservedCharacters))]
    public void Escape_Should_PutABackslashBefore_EachReservedCharacter(char reserved)
    {
        LittleText.Escape($"a{reserved}b").Should().Be($"a\\{reserved}b");
    }

    [Fact]
    public void ReservedCharacters_Should_BeTheFifteenOfTheFormat()
    {
        // The Text rule of the little grammar (Posts API, « little Text Format »).
        LittleText.ReservedCharacters.Should().HaveLength(15).And.Be(@"\|{}@[]()<>#*_~");
    }

    [Fact]
    public void Escape_Should_LeavePlainText_AsItIs()
    {
        const string text = "Question du jour .NET · EF Core · Medior. Tu as la réponse\u00A0? Viens la vérifier\u00A0: ok, 100 % & \"là\" !";

        LittleText.Escape(text).Should().Be(text);
    }

    [Fact]
    public void Escape_Should_EscapeEveryReservedCharacter_OfATheme()
    {
        LittleText.Escape("Generics <T> (C#) & [ref]").Should().Be(@"Generics \<T\> \(C\#\) & \[ref\]");
    }

    [Fact]
    public void Escape_Should_EscapeTheBackslash_SoThatEscapedTextStaysPlain()
    {
        LittleText.Escape(@"C:\temp\#1").Should().Be(@"C:\\temp\\\#1");
    }

    [Fact]
    public void Escape_Should_LeaveTheLinkOfThePost_AsItIs()
    {
        const string fr = "https://dotdojo.maconsult.ltd/question-du-jour?src=linkedin";
        const string en = "https://dotdojo.maconsult.ltd/en/question-du-jour?src=linkedin";

        LittleText.Escape(fr).Should().Be(fr);
        LittleText.Escape(en).Should().Be(en);
    }

    [Fact]
    public void Escape_Should_EscapeAReservedCharacter_OfAnAddress()
    {
        // An address is plain text too: a reserved character in it would open an element.
        LittleText.Escape("https://example.org/a_b").Should().Be(@"https://example.org/a\_b");
    }

    [Theory]
    [InlineData("dotnet", @"{hashtag|\#|dotnet}")]
    [InlineData("csharp", @"{hashtag|\#|csharp}")]
    [InlineData("PSM1", @"{hashtag|\#|PSM1}")]
    public void Hashtag_Should_UseTheHashtagTemplate(string tag, string expected)
    {
        LittleText.Hashtag(tag).Should().Be(expected);
    }

    [Theory]
    [InlineData("dot net")]
    [InlineData("c#")]
    [InlineData("#dotnet")]
    [InlineData("ef_core")]
    [InlineData("équipe")]
    public void Hashtag_Should_RefuseATag_ThatIsNotOneAsciiWord(string tag)
    {
        Action act = () => LittleText.Hashtag(tag);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Hashtag_Should_RefuseAnEmptyTag()
    {
        Action act = () => LittleText.Hashtag(string.Empty);

        act.Should().Throw<ArgumentException>();
    }
}
