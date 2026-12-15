using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Connections;
using DotDojo.Modules.Diffusion.Domain.Posts;

namespace DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;

internal sealed class PublishQuestionOfTheDayCommandHandler(
    IDiffusionPostRepository repository,
    IUnitOfWork unitOfWork,
    IQuestionOfTheDayCardSource cards,
    IDryRunPublisher dryRun,
    ILinkedInConnectionRepository connections,
    IAccessTokenProtector tokens,
    IEmailSender email,
    IDateTimeProvider clock)
    : ICommandHandler<PublishQuestionOfTheDayCommand, PublishOutcome>
{
    public async Task<Result<PublishOutcome>> Handle(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        if (!request.DryRun)
        {
            return await PublishAsync(request, cancellationToken);
        }

        // A day is handled once per channel, whatever came of it: a second run never posts again.
        if (await repository.GetAsync(request.Day, Channels.LinkedIn, cancellationToken) is not null)
        {
            return PublishOutcome.AlreadyHandled;
        }

        QuestionOfTheDayCard? card = await cards.GetAsync(request.Day, request.Language, cancellationToken);
        if (card is null)
        {
            return PublishOutcome.NoQuestion;
        }

        // The day is reserved before anything leaves: the unique index (day, channel) refuses a concurrent run.
        var post = DiffusionPost.Plan(request.Day, Channels.LinkedIn, request.Language, clock.UtcNow);
        if (!await ReserveAsync(post, cancellationToken))
        {
            return PublishOutcome.AlreadyHandled;
        }

        // The dry run never reads the token: without a connection, the author stays a placeholder.
        var draft = new LinkedInPostDraft(
            request.Day,
            request.Language,
            card.Format,
            PostCommentary.Compose(card, request.Language, request.PublicBaseUrl),
            PostCommentary.AltText(card, request.Language),
            card.Png);

        try
        {
            await dryRun.RecordAsync(draft, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            post.RecordFailure(exception.Message, clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<PublishOutcome>(DiffusionErrors.DryRunFailed(exception.Message));
        }

        post.RecordDryRun(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PublishOutcome.DryRun;
    }

    private async Task<Result<PublishOutcome>> PublishAsync(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        if (await repository.GetAsync(request.Day, Channels.LinkedIn, cancellationToken) is not null)
        {
            return PublishOutcome.AlreadyHandled;
        }

        DateTime now = clock.UtcNow;
        LinkedInConnection? connection = await connections.GetAsync(Channels.LinkedIn, cancellationToken);
        Error? blocked = connection switch
        {
            null => LinkedInErrors.NotConnected,
            _ when connection.IsExpired(now) => LinkedInErrors.TokenExpired(connection.ExpiresOnUtc),
            _ when tokens.Unprotect(connection.ProtectedAccessToken) is null => LinkedInErrors.TokenUnreadable,
            _ => null
        };

        if (blocked is null)
        {
            // A usable token: sending to LinkedIn is not there yet, so nothing is reserved.
            return Result.Failure<PublishOutcome>(DiffusionErrors.PublishingUnavailable);
        }

        // No usable token: the day is marked as failed, so neither a rerun nor a retry loop tries it again, and the
        // owner is told by mail.
        var post = DiffusionPost.Plan(request.Day, Channels.LinkedIn, request.Language, now);
        if (!await ReserveAsync(post, cancellationToken))
        {
            return PublishOutcome.AlreadyHandled;
        }

        post.RecordFailure(blocked.Description, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await email.SendAsync(LinkedInAlerts.PublishBlocked(request.Day, connection, now), cancellationToken);

        return Result.Failure<PublishOutcome>(blocked);
    }

    private async Task<bool> ReserveAsync(DiffusionPost post, CancellationToken cancellationToken)
    {
        repository.Add(post);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (PostAlreadyExistsException)
        {
            return false;
        }
    }
}
