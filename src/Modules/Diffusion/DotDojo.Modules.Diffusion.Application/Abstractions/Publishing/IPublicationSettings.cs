namespace DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;

/// <summary>
/// Les réglages de la publication que la page de gestion lit pour « Publier maintenant » : l'interrupteur général, la
/// langue du post et l'adresse publique du site. L'infrastructure les tire de la configuration.
/// </summary>
public interface IPublicationSettings
{
    /// <summary>L'interrupteur général (<c>Diffusion:LinkedIn:Enabled</c>) : éteint, rien ne part.</summary>
    bool Enabled { get; }

    /// <summary>La langue du texte et de l'image : <c>fr</c> ou <c>en</c>.</summary>
    string Language { get; }

    /// <summary>L'adresse publique du site, pour le lien du post (<c>DotDojo:PublicBaseUrl</c>).</summary>
    Uri PublicBaseUrl { get; }
}
