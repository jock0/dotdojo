namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>
/// Les sources que le compteur de la question du jour reconnaît, et la règle qui range une réponse sous l'une d'elles :
/// le site qui affiche le widget, la page de DotDojo, ou la source qu'un lien nomme ; tout le reste compte comme
/// <see cref="Other"/>.
/// </summary>
public static class AnswerSources
{
    /// <summary>La page Question du jour de DotDojo, ouverte sans source.</summary>
    public const string Site = "dotdojo.maconsult.ltd";

    /// <summary>Une réponse venue d'un site non autorisé, ou d'un lien dont la source est inconnue.</summary>
    public const string Other = "autre";

    /// <summary>
    /// Les sources qu'un lien vers la page peut nommer par <c>?src=</c>, en plus des sites autorisés à afficher le
    /// widget (<c>Widget:AllowedOrigins</c>) : la seule liste à compléter pour en accepter une nouvelle.
    /// </summary>
    public static IReadOnlyList<string> LinkNames { get; } = ["linkedin"];

    /// <summary>
    /// Les sources acceptées dans <c>?src=</c> : le nom des sites autorisés (<c>https://maconsult.ltd</c> →
    /// <c>maconsult.ltd</c>), puis <see cref="LinkNames"/>.
    /// </summary>
    public static IReadOnlySet<string> Accepted(IEnumerable<string> allowedOrigins)
    {
        ArgumentNullException.ThrowIfNull(allowedOrigins);

        HashSet<string> accepted = new(StringComparer.Ordinal);
        foreach (string origin in allowedOrigins)
        {
            if (Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri))
            {
                accepted.Add(uri.Host.ToLowerInvariant());
            }
        }

        accepted.UnionWith(LinkNames);
        return accepted;
    }

    /// <summary>
    /// La source d'une réponse. Un appel venu d'un autre site (en-tête <c>Origin</c>) prend le nom de ce site s'il est
    /// autorisé, sinon <see cref="Other"/> ; un appel de la page de DotDojo prend la source que nomme son lien si elle
    /// est acceptée, sinon <see cref="Site"/>, comme sans lien (brief du 14/12).
    /// </summary>
    /// <param name="origin">L'en-tête <c>Origin</c> de l'appel, absent hors navigateur.</param>
    /// <param name="host">L'hôte que l'appel a visé (<c>Host</c>), pour reconnaître la page de DotDojo.</param>
    /// <param name="requestedSource">La source que la page a reçue dans <c>?src=</c>, s'il y en a une.</param>
    /// <param name="allowedOrigins">Les sites autorisés à afficher le widget.</param>
    public static AnswerSource Resolve(
        string? origin,
        string host,
        string? requestedSource,
        IReadOnlyCollection<string> allowedOrigins)
    {
        ArgumentNullException.ThrowIfNull(allowedOrigins);

        Uri? from = null;
        bool fromThisSite = string.IsNullOrEmpty(origin)
            || Uri.TryCreate(origin, UriKind.Absolute, out from)
                && (string.Equals(from.Authority, host, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(from.Host, Site, StringComparison.OrdinalIgnoreCase));

        if (!fromThisSite)
        {
            bool allowed = from is not null && allowedOrigins.Any(o =>
                Uri.TryCreate(o, UriKind.Absolute, out Uri? uri)
                && string.Equals(uri.GetLeftPart(UriPartial.Authority), from.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase));

            return new AnswerSource(allowed ? from!.Host.ToLowerInvariant() : Other, AnswerChannel.Widget);
        }

        if (string.IsNullOrWhiteSpace(requestedSource))
        {
            return new AnswerSource(Site, AnswerChannel.Page);
        }

        string name = requestedSource.Trim().ToLowerInvariant();
        return Accepted(allowedOrigins).Contains(name)
            ? new AnswerSource(name, AnswerChannel.Link)
            : new AnswerSource(Site, AnswerChannel.Page);
    }
}
