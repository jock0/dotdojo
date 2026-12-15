using System.Text;

namespace DotDojo.Modules.Diffusion.Application.LinkedIn;

/// <summary>
/// Le format de texte « little » du <c>commentary</c> d'un post LinkedIn (Posts API, « little Text Format »). Un
/// caractère réservé laissé tel quel ouvre une mention, un hashtag ou un modèle : le post est tronqué ou refusé.
/// Chaque caractère réservé du texte brut est échappé par une barre oblique inverse ; un hashtag s'écrit avec le
/// modèle de hashtag.
/// </summary>
public static class LittleText
{
    /// <summary>Les caractères que le format réserve, chacun échappé par une barre oblique inverse.</summary>
    public const string ReservedCharacters = @"\|{}@[]()<>#*_~";

    /// <summary>
    /// <paramref name="text"/> en texte brut : <c>C# &lt;T&gt;</c> devient <c>C\# \&lt;T\&gt;</c>. La barre oblique
    /// inverse est échappée elle aussi : un texte déjà échappé n'est jamais lu comme un élément.
    /// </summary>
    public static string Escape(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var escaped = new StringBuilder(text.Length + 8);
        foreach (char character in text)
        {
            if (ReservedCharacters.Contains(character, StringComparison.Ordinal))
            {
                escaped.Append('\\');
            }

            escaped.Append(character);
        }

        return escaped.ToString();
    }

    /// <summary>
    /// Un hashtag écrit avec le modèle de hashtag, <c>{hashtag|\#|dotnet}</c>, que LinkedIn affiche <c>#dotnet</c>.
    /// L'étiquette est un seul mot de lettres et chiffres ASCII : tout autre caractère demanderait un échappement.
    /// </summary>
    public static string Hashtag(string tag)
    {
        ArgumentException.ThrowIfNullOrEmpty(tag);
        if (!tag.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException($"A hashtag is one word of ASCII letters and digits: '{tag}'.", nameof(tag));
        }

        return $@"{{hashtag|\#|{tag}}}";
    }
}
