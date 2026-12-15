using System.Globalization;
using System.Resources;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;

namespace DotDojo.Modules.Diffusion.Application.LinkedIn;

/// <summary>
/// Le texte du post, tiré des modèles en ressources (PostTemplates.resx, PostTemplates.fr.resx) : le thème et le
/// niveau, une invitation à répondre, le lien vers la page, puis au plus <see cref="MaxHashtags"/> hashtags. Il ne
/// donne jamais la réponse : la carte dont il part ne la porte pas.
/// </summary>
public static class PostCommentary
{
    /// <summary>Le nombre maximal de hashtags d'un post.</summary>
    public const int MaxHashtags = 3;

    /// <summary>La source sous laquelle la page compte les réponses venues du post (ADR 0012).</summary>
    public const string Source = "linkedin";

    private static readonly ResourceManager Templates = new(
        "DotDojo.Modules.Diffusion.Application.LinkedIn.PostTemplates",
        typeof(PostCommentary).Assembly);

    /// <summary>
    /// Le texte du post au format little : le modèle échappé comme texte brut, puis les hashtags.
    /// <paramref name="publicBaseUrl"/> est le réglage <c>DotDojo:PublicBaseUrl</c>.
    /// </summary>
    public static string Compose(QuestionOfTheDayCard card, string language, Uri publicBaseUrl)
    {
        ArgumentNullException.ThrowIfNull(card);

        string text = Format(
            "Commentary",
            language,
            Subject(card.ThemeCode),
            card.ThemeLabel,
            card.Level,
            Link(publicBaseUrl, language));

        return $"{LittleText.Escape(text)} {string.Join(' ', Hashtags(card.ThemeCode).Select(LittleText.Hashtag))}";
    }

    /// <summary>La description de l'image pour les lecteurs d'écran, en texte brut (hors format little).</summary>
    public static string AltText(QuestionOfTheDayCard card, string language)
    {
        ArgumentNullException.ThrowIfNull(card);

        return Format("AltText", language, card.ThemeLabel, card.Level);
    }

    /// <summary>
    /// La page de la question du jour, comptée sous <see cref="Source"/> :
    /// <c>https://dotdojo.maconsult.ltd/question-du-jour?src=linkedin</c>, sous <c>/en/</c> en anglais.
    /// </summary>
    public static string Link(Uri publicBaseUrl, string language)
    {
        ArgumentNullException.ThrowIfNull(publicBaseUrl);

        string root = publicBaseUrl.AbsoluteUri.TrimEnd('/');
        string page = language == Languages.English ? "en/question-du-jour" : "question-du-jour";
        return $"{root}/{page}?src={Source}";
    }

    /// <summary>Les hashtags d'un thème, sans le signe : ceux de Scrum pour un thème Scrum, ceux de .NET sinon.</summary>
    public static IReadOnlyList<string> Hashtags(string themeCode) =>
        IsScrum(themeCode) ? ["scrum", "agile"] : ["dotnet", "csharp"];

    private static string Subject(string themeCode) => IsScrum(themeCode) ? "Scrum" : ".NET";

    private static bool IsScrum(string themeCode) => themeCode.StartsWith("scrum.", StringComparison.Ordinal);

    private static string Format(string name, string language, params object[] values)
    {
        var culture = CultureInfo.GetCultureInfo(Languages.Of(language));
        string template = Templates.GetString(name, culture)
                          ?? throw new InvalidOperationException($"The post template {name} is missing.");

        return string.Format(culture, template, values);
    }
}
