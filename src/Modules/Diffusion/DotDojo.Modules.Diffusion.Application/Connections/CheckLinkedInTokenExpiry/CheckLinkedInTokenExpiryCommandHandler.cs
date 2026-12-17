using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;

namespace DotDojo.Modules.Diffusion.Application.Connections.CheckLinkedInTokenExpiry;

internal sealed class CheckLinkedInTokenExpiryCommandHandler(
    ILinkedInConnectionRepository connections,
    IUnitOfWork unitOfWork,
    IEmailSender email,
    IDateTimeProvider clock)
    : ICommandHandler<CheckLinkedInTokenExpiryCommand, TokenExpiryCheck>
{
    public async Task<Result<TokenExpiryCheck>> Handle(
        CheckLinkedInTokenExpiryCommand request,
        CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        LinkedInConnection? connection = await connections.GetAsync(Channels.LinkedIn, cancellationToken);
        var view = LinkedInConnectionView.Of(connection, now);

        if (connection is null || connection.ExpiresOnUtc - now > LinkedInConnection.ExpiryAlertNotice)
        {
            return new TokenExpiryCheck(view, ExpiryAlert.NotDue);
        }

        if (!connection.NeedsExpiryAlert(now))
        {
            return new TokenExpiryCheck(view, ExpiryAlert.AlreadySent);
        }

        // Recorded only once the mail is gone: a failed send is tried again by the check of the next day.
        Result sent = await email.SendAsync(LinkedInAlerts.Expiry(connection, now), cancellationToken);
        if (sent.IsFailure)
        {
            return new TokenExpiryCheck(view, ExpiryAlert.Failed);
        }

        connection.RecordExpiryAlert(now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new TokenExpiryCheck(view, ExpiryAlert.Sent);
    }
}
