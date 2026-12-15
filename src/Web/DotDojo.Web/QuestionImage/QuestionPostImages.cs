using DotDojo.Web.Api;
using DotDojo.Web.Catalog;
using Microsoft.Extensions.Options;

namespace DotDojo.Web.QuestionImage;

/// <summary>
/// L'image de la question du jour pour un post sur un réseau social, dessinée en mémoire par le moteur de la route de
/// l'image (ADR 0013), sans HTTP : en paysage, ou en carré quand le moteur le recommande. L'hôte la passe au module
/// Diffusion, qui ne connaît ni le site ni la banque.
/// </summary>
public sealed class QuestionPostImages
{
    private readonly IDojoApi _api;
    private readonly IOptions<PublicSite> _site;

    internal QuestionPostImages(IDojoApi api, IOptions<PublicSite> site)
    {
        _api = api;
        _site = site;
    }

    /// <summary>
    /// L'image de la question du jour <paramref name="day"/> (UTC) en <paramref name="language"/> (<c>fr</c> ou
    /// <c>en</c>), avec le thème tel que le site l'écrit ; nulle tant que la banque est vide.
    /// </summary>
    public async Task<QuestionPostImage?> DrawAsync(DateOnly day, string language, CancellationToken cancellationToken = default)
    {
        string lang = language == Languages.English ? Languages.English : Languages.French;
        QuestionView? question = await _api.GetQuestionOfTheDayAsync(day, cancellationToken);
        if (question is null)
        {
            return null;
        }

        DrawnCard card = QuestionCardDrawing.DrawForPost(question, lang, _site.Value.Address);
        return new QuestionPostImage(
            card.Png,
            question.ThemeCode,
            ThemeCatalog.Get(question.ThemeCode).Label.In(lang),
            question.Level,
            card.Format == QuestionImageFormat.Square);
    }
}

/// <summary>L'image de la question du jour pour un post, avec ce que le texte du post en dit.</summary>
/// <param name="Png">L'image, au format PNG.</param>
/// <param name="ThemeCode">Le thème de la question (<c>dotnet.efcore</c>).</param>
/// <param name="ThemeLabel">Le libellé du thème dans la langue demandée (« EF Core »).</param>
/// <param name="Level">Le niveau, de Junior à Expert.</param>
/// <param name="IsSquare">Vrai pour le carré (1080 × 1080), faux pour le paysage (1200 × 627).</param>
public sealed record QuestionPostImage(
    ReadOnlyMemory<byte> Png,
    string ThemeCode,
    string ThemeLabel,
    string Level,
    bool IsSquare);
