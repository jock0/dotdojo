using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;

namespace DotDojo.Modules.Diffusion.Application.Connections.GetLinkedInConnection;

/// <summary>L'état de la connexion à LinkedIn, pour la page de gestion : l'auteur et l'expiration, jamais le jeton.</summary>
public sealed record GetLinkedInConnectionQuery : IQuery<LinkedInConnectionView>;

internal sealed class GetLinkedInConnectionQueryHandler(ILinkedInConnectionRepository connections, IDateTimeProvider clock)
    : IQueryHandler<GetLinkedInConnectionQuery, LinkedInConnectionView>
{
    public async Task<Result<LinkedInConnectionView>> Handle(
        GetLinkedInConnectionQuery request,
        CancellationToken cancellationToken) =>
        LinkedInConnectionView.Of(await connections.GetAsync(Channels.LinkedIn, cancellationToken), clock.UtcNow);
}
