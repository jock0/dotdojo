namespace DotDojo.Web;

/// <summary>
/// Les liens externes du site (section <c>Site</c> de la configuration) ; un lien vide n'est pas affiché, par
/// exemple le code source tant que le dépôt public n'est pas ouvert.
/// </summary>
internal sealed class SiteLinks
{
    /// <summary>Le nom de la section de configuration.</summary>
    public const string Section = "Site";

    /// <summary>L'adresse du dépôt public du code.</summary>
    public string SourceCodeUrl { get; init; } = string.Empty;

    /// <summary>L'adresse du site de documentation.</summary>
    public string DocumentationUrl { get; init; } = string.Empty;

    /// <summary>L'adresse du site de M.A CONSULT.</summary>
    public string CompanyUrl { get; init; } = "https://maconsult.ltd";

    /// <summary>
    /// L'adresse publique du site, sans schéma, écrite au pied de l'image de la question du jour : celle de la
    /// production, même quand l'image est produite ailleurs.
    /// </summary>
    public string SiteAddress { get; init; } = "dotdojo.maconsult.ltd";
}
