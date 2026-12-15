using DotDojo.Common.Application.Clock;
using DotDojo.Common.Application.Messaging;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Abstractions.Cards;
using DotDojo.Modules.Diffusion.Application.Abstractions.Data;
using DotDojo.Modules.Diffusion.Application.Abstractions.Publishing;
using DotDojo.Modules.Diffusion.Application.LinkedIn;
using DotDojo.Modules.Diffusion.Domain.Posts;

namespace DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;

internal sealed class PublishQuestionOfTheDayCommandHandler(
    IDiffusionPostRepository repository,
    IUnitOfWork unitOfWork,
    IQuestionOfTheDayCardSource cards,
    IDryRunPublisher dryRun,
    IDateTimeProvider clock)
    : ICommandHandler<PublishQuestionOfTheDayCommand, PublishOutcome>
{
    public async Task<Result<PublishOutcome>> Handle(
        PublishQuestionOfTheDayCommand request,
        CancellationToken cancellationToken)
    {
        if (!request.DryRun)
        {
            return Result.Failure<PublishOutcome>(DiffusionErrors.PublishingUnavailable);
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
        repository.Add(post);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (PostAlreadyExistsException)
        {
            return PublishOutcome.AlreadyHandled;
        }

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
}
