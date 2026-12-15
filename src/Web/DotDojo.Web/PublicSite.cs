namespace DotDojo.Web;

/// <summary>
/// L'adresse publique de DotDojo (réglage <c>DotDojo:PublicBaseUrl</c>), celle que le site écrit pour qu'on la
/// recopie : les extraits « Mets-la sur ton site » et le pied de l'image de la question du jour. Elle ne se lit jamais
/// dans la requête (<c>Host</c>) : derrière un proxy ou en local, ce serait l'adresse interne.
/// </summary>
internal sealed class PublicSite
{
    /// <summary>Le nom de la section de configuration.</summary>
    public const string Section = "DotDojo";

    /// <summary>L'adresse de production, par défaut.</summary>
    public const string DefaultBaseUrl = "https://dotdojo.maconsult.ltd";

    /// <summary>L'adresse publique du site, avec son schéma : <c>https://dotdojo.maconsult.ltd</c>.</summary>
    public string PublicBaseUrl { get; init; } = DefaultBaseUrl;

    /// <summary>L'adresse sans schéma ni barre finale, telle que l'image l'écrit : <c>dotdojo.maconsult.ltd</c>.</summary>
    public string Address => Base.Authority + Base.AbsolutePath.TrimEnd('/');

    private Uri Base => new(PublicBaseUrl, UriKind.Absolute);

    /// <summary>Une adresse du site : <c>Url("api/widget/stats")</c> → <c>https://dotdojo.maconsult.ltd/api/widget/stats</c>.</summary>
    public string Url(string path) => $"{PublicBaseUrl.TrimEnd('/')}/{path.TrimStart('/')}";

    /// <summary>Vrai pour une adresse absolue en <c>http</c> ou <c>https</c>, sans requête ni fragment.</summary>
    public static bool IsValid(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && uri.Query.Length == 0
        && uri.Fragment.Length == 0;
}
