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
    ILinkedInPublisher linkedIn,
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
        // A day is handled once per channel, whatever came of it: a second run never posts again.
        if (await repository.GetAsync(request.Day, Channels.LinkedIn, cancellationToken) is not null)
        {
            return PublishOutcome.AlreadyHandled;
        }

        return request.DryRun
            ? await RehearseAsync(request, cancellationToken)
            : await PublishAsync(request, cancellationToken);
    }

    private async Task<Result<PublishOutcome>> RehearseAsync(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        (Result<PublishOutcome>? stop, DiffusionPost? post, LinkedInPostDraft? draft) =
            await PrepareAsync(request, cancellationToken);
        if (stop is not null)
        {
            return stop;
        }

        // The dry run never reads the token: without a connection, the author stays a placeholder.
        try
        {
            await dryRun.RecordAsync(draft!, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            post!.RecordFailure(exception.Message, clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result.Failure<PublishOutcome>(DiffusionErrors.DryRunFailed(exception.Message));
        }

        post!.RecordDryRun(clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PublishOutcome.DryRun;
    }

    private async Task<Result<PublishOutcome>> PublishAsync(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        LinkedInConnection? connection = await connections.GetAsync(Channels.LinkedIn, cancellationToken);
        string? accessToken = connection is null || connection.IsExpired(now)
            ? null
            : tokens.Unprotect(connection.ProtectedAccessToken);
        Error? blocked = connection switch
        {
            null => LinkedInErrors.NotConnected,
            _ when connection.IsExpired(now) => LinkedInErrors.TokenExpired(connection.ExpiresOnUtc),
            _ when accessToken is null => LinkedInErrors.TokenUnreadable,
            _ => null
        };

        if (blocked is not null)
        {
            // No usable token: the day is marked as failed, so neither a rerun nor a retry loop tries it again, and
            // the owner is told by mail.
            var failed = DiffusionPost.Plan(request.Day, Channels.LinkedIn, request.Language, now);
            if (!await ReserveAsync(failed, cancellationToken))
            {
                return PublishOutcome.AlreadyHandled;
            }

            failed.RecordFailure(blocked.Description, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await email.SendAsync(LinkedInAlerts.PublishBlocked(request.Day, connection, now), cancellationToken);

            return Result.Failure<PublishOutcome>(blocked);
        }

        (Result<PublishOutcome>? stop, DiffusionPost? post, LinkedInPostDraft? draft) =
            await PrepareAsync(request, cancellationToken);
        if (stop is not null)
        {
            return stop;
        }

        // The day is reserved (Planned) before anything leaves: whatever happens from here, it is never sent again.
        Result<string> published = await linkedIn.PublishAsync(accessToken!, connection!.AuthorUrn, draft!, cancellationToken);
        if (published.IsFailure)
        {
            post!.RecordFailure(published.Error.Description, clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await email.SendAsync(LinkedInAlerts.PublishFailed(request.Day, published.Error), cancellationToken);

            return Result.Failure<PublishOutcome>(published.Error);
        }

        post!.RecordPublished(published.Value, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PublishOutcome.Published;
    }

    // Draws the card and reserves the day; returns an outcome when there is nothing to send.
    private async Task<(Result<PublishOutcome>? Stop, DiffusionPost? Post, LinkedInPostDraft? Draft)> PrepareAsync(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        QuestionOfTheDayCard? card = await cards.GetAsync(request.Day, request.Language, cancellationToken);
        if (card is null)
        {
            return (PublishOutcome.NoQuestion, null, null);
        }

        // The unique index (day, channel) refuses a concurrent run.
        var post = DiffusionPost.Plan(request.Day, Channels.LinkedIn, request.Language, clock.UtcNow);
        if (!await ReserveAsync(post, cancellationToken))
        {
            return (PublishOutcome.AlreadyHandled, null, null);
        }

        var draft = new LinkedInPostDraft(
            request.Day,
            request.Language,
            card.Format,
            PostCommentary.Compose(card, request.Language, request.PublicBaseUrl),
            PostCommentary.AltText(card, request.Language),
            card.Png);

        return (null, post, draft);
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
