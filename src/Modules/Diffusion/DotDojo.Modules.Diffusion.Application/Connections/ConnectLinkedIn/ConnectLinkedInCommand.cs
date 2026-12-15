using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Diffusion.Application.Connections.ConnectLinkedIn;

/// <summary>
/// Termine la connexion à LinkedIn : échange le code reçu sur l'adresse de rappel contre un jeton, lit l'auteur sur
/// <c>/v2/userinfo</c>, puis enregistre le jeton chiffré et sa date d'expiration. Remplace le jeton précédent. La page
/// de rappel l'envoie, une fois le <c>state</c> vérifié.
/// </summary>
/// <param name="Code">Le code d'autorisation, à usage unique ; il n'apparaît jamais dans un journal.</param>
public sealed record ConnectLinkedInCommand(string Code) : ICommand<LinkedInConnectionView>
{
    /// <summary>Le nom de la commande, jamais le code : une commande écrite au journal par mégarde ne le livre pas.</summary>
    public override string ToString() => $"{nameof(ConnectLinkedInCommand)} {{ Code = *** }}";
}
