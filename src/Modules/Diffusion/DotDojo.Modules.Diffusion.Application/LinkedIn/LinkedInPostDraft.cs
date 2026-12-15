using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;

namespace DotDojo.Modules.Diffusion.Application.LinkedIn;

/// <summary>
/// Un post prêt à partir vers LinkedIn : son texte au format little, la description et les octets de son image.
/// L'auteur et l'identifiant de l'image ne sont connus qu'après la connexion et l'envoi de l'image : le corps de la
/// requête porte des marqueurs à leur place.
/// </summary>
/// <param name="Day">Le jour (UTC) de la question.</param>
/// <param name="Language">La langue du post.</param>
/// <param name="Format">Le format de l'image.</param>
/// <param name="Commentary">Le texte du post, déjà au format little.</param>
/// <param name="AltText">La description de l'image pour les lecteurs d'écran.</param>
/// <param name="Image">L'image, au format PNG.</param>
public sealed record LinkedInPostDraft(
    DateOnly Day,
    string Language,
    CardFormat Format,
    string Commentary,
    string AltText,
    ReadOnlyMemory<byte> Image)
{
    /// <summary>Le marqueur de l'auteur : l'URN du membre, lue une fois connecté.</summary>
    public const string AuthorPlaceholder = "urn:li:person:{member}";

    /// <summary>Le marqueur de l'image : l'URN que LinkedIn donne à l'image une fois envoyée.</summary>
    public const string ImagePlaceholder = "urn:li:image:{uploaded}";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        // Readable in the log and on disk: accented letters and the middle dot stay as they are.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    /// <summary>
    /// Le corps de <c>POST /rest/posts</c> tel que l'essai l'écrit : l'auteur et l'image sont des marqueurs
    /// (<see cref="AuthorPlaceholder"/>, <see cref="ImagePlaceholder"/>).
    /// </summary>
    public string RequestBody() => RequestBody(AuthorPlaceholder, ImagePlaceholder);

    /// <summary>
    /// Le corps de <c>POST /rest/posts</c> (Posts API) : un post public dans le fil principal, de
    /// <paramref name="author"/>, avec l'image <paramref name="image"/> (<c>urn:li:image:…</c>) et sa description.
    /// Aucun jeton : il passe dans un en-tête, jamais dans le corps.
    /// </summary>
    public string RequestBody(string author, string image) => JsonSerializer.Serialize(
        new
        {
            author,
            commentary = Commentary,
            visibility = "PUBLIC",
            distribution = new
            {
                feedDistribution = "MAIN_FEED",
                targetEntities = Array.Empty<object>(),
                thirdPartyDistributionChannels = Array.Empty<object>()
            },
            content = new { media = new { id = image, altText = AltText } },
            lifecycleState = "PUBLISHED",
            isReshareDisabledByAuthor = false
        },
        Json);

    /// <summary>
    /// Le nom des fichiers d'un essai, sans extension : <c>dotdojo-linkedin-2026-12-15-fr-paysage</c>.
    /// </summary>
    public string FileName => string.Create(
        CultureInfo.InvariantCulture,
        $"dotdojo-linkedin-{Day:yyyy-MM-dd}-{Language}-{(Format == CardFormat.Square ? "carre" : "paysage")}");
}
