using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;

namespace DotDojo.Modules.Diffusion.Application.Connections.GetLinkedInAuthorizationUrl;

/// <summary>
/// L'adresse de la page d'autorisation de LinkedIn, avec le <paramref name="State"/> anti-CSRF que la page de
/// connexion vient de tirer ; un échec quand l'application LinkedIn n'est pas configurée.
/// </summary>
/// <param name="State">La valeur aléatoire que le rappel devra rendre.</param>
public sealed record GetLinkedInAuthorizationUrlQuery(string State) : IQuery<Uri>;

internal sealed class GetLinkedInAuthorizationUrlQueryHandler(ILinkedInOAuthClient linkedIn)
    : IQueryHandler<GetLinkedInAuthorizationUrlQuery, Uri>
{
    public Task<Result<Uri>> Handle(GetLinkedInAuthorizationUrlQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(linkedIn.AuthorizationUrl(request.State));
}
