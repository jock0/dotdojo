namespace DotDojo.Modules.Diffusion.Application.Abstractions.Cards;

/// <summary>
/// L'image de la question du jour, dessinée en mémoire. Diffusion ne connaît ni la banque de questions ni le dessin :
/// l'hôte implémente ce port avec le moteur du site (ADR 0013), sans passer par HTTP.
/// </summary>
public interface IQuestionOfTheDayCardSource
{
    /// <summary>
    /// La carte de la question du jour <paramref name="day"/> (UTC, comme le widget) en <paramref name="language"/>
    /// (<c>fr</c> ou <c>en</c>), ou null tant que la banque est vide.
    /// </summary>
    Task<QuestionOfTheDayCard?> GetAsync(DateOnly day, string language, CancellationToken cancellationToken = default);
}

/// <summary>Le format de la carte.</summary>
public enum CardFormat
{
    /// <summary>1200 × 627, par défaut.</summary>
    Landscape,

    /// <summary>1080 × 1080, quand la question est trop longue pour se lire en paysage.</summary>
    Square
}

/// <summary>
/// L'image de la question du jour et ce que le texte du post en dit. Jamais la bonne réponse : l'image ne la dessine
/// pas, et la carte ne la porte pas.
/// </summary>
/// <param name="Png">L'image, au format PNG.</param>
/// <param name="ThemeCode">Le thème de la question (<c>dotnet.efcore</c>), qui choisit les hashtags.</param>
/// <param name="ThemeLabel">Le thème tel que le site l'écrit dans la langue demandée (« EF Core »).</param>
/// <param name="Level">Le niveau, de Junior à Expert (le même dans les deux langues).</param>
/// <param name="Format">Le format choisi : paysage, ou carré quand le moteur le recommande.</param>
public sealed record QuestionOfTheDayCard(
    ReadOnlyMemory<byte> Png,
    string ThemeCode,
    string ThemeLabel,
    string Level,
    CardFormat Format);
