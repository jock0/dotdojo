using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;

namespace DotDojo.Modules.Diffusion.Application.Connections.ConnectLinkedIn;

internal sealed class ConnectLinkedInCommandHandler(
    ILinkedInOAuthClient linkedIn,
    IAccessTokenProtector protector,
    ILinkedInConnectionRepository connections,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock)
    : ICommandHandler<ConnectLinkedInCommand, LinkedInConnectionView>
{
    public async Task<Result<LinkedInConnectionView>> Handle(
        ConnectLinkedInCommand request,
        CancellationToken cancellationToken)
    {
        Result<LinkedInAccessGrant> grant = await linkedIn.ExchangeCodeAsync(request.Code, cancellationToken);
        if (grant.IsFailure)
        {
            return Result.Failure<LinkedInConnectionView>(grant.Error);
        }

        // Without w_member_social the token could not post: better to say so now than on the next Tuesday.
        if (!grant.Value.CanPublish)
        {
            return Result.Failure<LinkedInConnectionView>(LinkedInErrors.PublishScopeMissing);
        }

        Result<string> member = await linkedIn.GetMemberIdAsync(grant.Value.AccessToken, cancellationToken);
        if (member.IsFailure)
        {
            return Result.Failure<LinkedInConnectionView>(member.Error);
        }

        DateTime now = clock.UtcNow;
        string authorUrn = $"urn:li:person:{member.Value}";
        string protectedToken = protector.Protect(grant.Value.AccessToken);
        DateTime expiresOnUtc = now + grant.Value.ExpiresIn;

        LinkedInConnection? connection = await connections.GetAsync(Channels.LinkedIn, cancellationToken);
        if (connection is null)
        {
            connection = LinkedInConnection.Connect(
                Channels.LinkedIn, authorUrn, protectedToken, grant.Value.Scope, expiresOnUtc, now);
            connections.Add(connection);
        }
        else
        {
            connection.Reconnect(authorUrn, protectedToken, grant.Value.Scope, expiresOnUtc, now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return LinkedInConnectionView.Of(connection, now);
    }
}
