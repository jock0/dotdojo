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
        DiffusionPost? existing = await repository.GetAsync(request.Day, Channels.LinkedIn, cancellationToken);

        // A dry run happens once per day and channel. A real post too; but a dry run sent nothing, so a real
        // publication takes its row over. Planned, Published and Failed stop everything.
        if (existing is not null && (request.DryRun || existing.Status != PostStatus.DryRun))
        {
            return PublishOutcome.AlreadyHandled;
        }

        return request.DryRun
            ? await RehearseAsync(request, cancellationToken)
            : await PublishAsync(request, existing, cancellationToken);
    }

    private async Task<Result<PublishOutcome>> RehearseAsync(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        QuestionOfTheDayCard? card = await cards.GetAsync(request.Day, request.Language, cancellationToken);
        if (card is null)
        {
            return PublishOutcome.NoQuestion;
        }

        DiffusionPost? post = await ReserveAsync(request, null, cancellationToken);
        if (post is null)
        {
            return PublishOutcome.AlreadyHandled;
        }

        // The dry run never reads the token: without a connection, the author stays a placeholder.
        try
        {
            await dryRun.RecordAsync(Draft(request, card), cancellationToken);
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
        DiffusionPost? dryRunRow,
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
            DiffusionPost? failed = await ReserveAsync(request, dryRunRow, cancellationToken);
            if (failed is null)
            {
                return PublishOutcome.AlreadyHandled;
            }

            failed.RecordFailure(blocked.Description, now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await email.SendAsync(LinkedInAlerts.PublishBlocked(request.Day, connection, now), cancellationToken);

            return Result.Failure<PublishOutcome>(blocked);
        }

        QuestionOfTheDayCard? card = await cards.GetAsync(request.Day, request.Language, cancellationToken);
        if (card is null)
        {
            return PublishOutcome.NoQuestion;
        }

        // The day is reserved (Planned) before anything leaves: whatever happens from here, it is never sent again.
        DiffusionPost? post = await ReserveAsync(request, dryRunRow, cancellationToken);
        if (post is null)
        {
            return PublishOutcome.AlreadyHandled;
        }

        Result<string> published = await linkedIn.PublishAsync(
            accessToken!,
            connection!.AuthorUrn,
            Draft(request, card),
            cancellationToken);
        if (published.IsFailure)
        {
            post.RecordFailure(published.Error.Description, clock.UtcNow);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await email.SendAsync(LinkedInAlerts.PublishFailed(request.Day, published.Error), cancellationToken);

            return Result.Failure<PublishOutcome>(published.Error);
        }

        post.RecordPublished(published.Value, clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return PublishOutcome.Published;
    }

    /// <summary>
    /// The row of the day in the Planned state, or null when another run has it: a new row, refused by the unique index
    /// (day, channel) to a concurrent run; or the row of a dry run, taken over by a conditional update that only one
    /// run wins.
    /// </summary>
    private async Task<DiffusionPost?> ReserveAsync(
        PublishQuestionOfTheDayCommand request,
        DiffusionPost? dryRunRow,
        CancellationToken cancellationToken)
    {
        DateTime now = clock.UtcNow;
        if (dryRunRow is not null)
        {
            if (!await repository.TryResumeDryRunAsync(request.Day, Channels.LinkedIn, now, cancellationToken))
            {
                return null;
            }

            // The database row is Planned already; the tracked entity follows it.
            dryRunRow.ResumeFromDryRun(now);
            return dryRunRow;
        }

        var post = DiffusionPost.Plan(request.Day, Channels.LinkedIn, request.Language, now);
        repository.Add(post);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return post;
        }
        catch (PostAlreadyExistsException)
        {
            return null;
        }
    }

    private static LinkedInPostDraft Draft(PublishQuestionOfTheDayCommand request, QuestionOfTheDayCard card) =>
        new(
            request.Day,
            request.Language,
            card.Format,
            PostCommentary.Compose(card, request.Language, request.PublicBaseUrl),
            PostCommentary.AltText(card, request.Language),
            card.Png);
}
