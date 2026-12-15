using DotDojo.Common.Domain;

namespace DotDojo.Modules.Diffusion.Domain.Posts;

/// <summary>
/// Le post de la question d'un jour sur un canal. Il y en a au plus un par jour et par canal (un index unique) : une
/// tâche relancée le même jour le retrouve et n'envoie plus rien.
/// </summary>
public sealed class DiffusionPost : Entity
{
    /// <summary>La longueur maximale du message d'erreur gardé, celle de sa colonne.</summary>
    public const int ErrorMaxLength = 2000;

    private DiffusionPost()
    {
    }

    /// <summary>L'identifiant de la ligne.</summary>
    public Guid Id { get; private set; }

    /// <summary>Le jour (UTC) de la question du jour que montre le post.</summary>
    public DateOnly QuestionDay { get; private set; }

    /// <summary>Le réseau, <see cref="Channels.LinkedIn"/>.</summary>
    public string Channel { get; private set; } = string.Empty;

    /// <summary>La langue du texte et de l'image : <c>fr</c> ou <c>en</c>.</summary>
    public string Language { get; private set; } = string.Empty;

    /// <summary>L'état du post.</summary>
    public PostStatus Status { get; private set; }

    /// <summary>L'identifiant que le réseau a donné au post (<c>urn:li:share:…</c>), une fois publié.</summary>
    public string? PostUrn { get; private set; }

    /// <summary>L'heure UTC de la réservation du jour.</summary>
    public DateTime CreatedOnUtc { get; private set; }

    /// <summary>L'heure UTC du dernier changement d'état.</summary>
    public DateTime UpdatedOnUtc { get; private set; }

    /// <summary>La raison de l'échec, en anglais, pour le journal ; null sinon.</summary>
    public string? Error { get; private set; }

    /// <summary>Réserve le jour <paramref name="questionDay"/> sur <paramref name="channel"/> avant tout envoi.</summary>
    public static DiffusionPost Plan(DateOnly questionDay, string channel, string language, DateTime utcNow) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            QuestionDay = questionDay,
            Channel = channel,
            Language = language,
            Status = PostStatus.Planned,
            CreatedOnUtc = utcNow,
            UpdatedOnUtc = utcNow
        };

    /// <summary>L'essai est fait : la requête est au journal, l'image sur disque.</summary>
    public Result RecordDryRun(DateTime utcNow) => Move(PostStatus.DryRun, utcNow);

    /// <summary>
    /// Une publication réelle reprend le jour d'un essai : un essai n'a rien envoyé, aucun doublon n'est possible. Le
    /// post repasse à l'état planifié, puis sera publié ou en échec. Seul un essai se reprend ; la base le garantit
    /// d'abord par une mise à jour conditionnelle (<see cref="IDiffusionPostRepository.TryResumeDryRunAsync"/>).
    /// </summary>
    public Result ResumeFromDryRun(DateTime utcNow)
    {
        if (Status != PostStatus.DryRun)
        {
            return Result.Failure(DiffusionPostErrors.NotDryRun(Status));
        }

        Status = PostStatus.Planned;
        UpdatedOnUtc = utcNow;
        return Result.Success();
    }

    /// <summary>Le réseau a accepté le post sous l'identifiant <paramref name="postId"/> (<c>urn:li:share:…</c>).</summary>
    public Result RecordPublished(string postId, DateTime utcNow)
    {
        Result moved = Move(PostStatus.Published, utcNow);
        if (moved.IsSuccess)
        {
            PostUrn = postId;
        }

        return moved;
    }

    /// <summary>Le post a échoué ; le message est coupé à <see cref="ErrorMaxLength"/> caractères.</summary>
    public Result RecordFailure(string error, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(error);

        Result moved = Move(PostStatus.Failed, utcNow);
        if (moved.IsSuccess)
        {
            Error = error.Length > ErrorMaxLength ? error[..ErrorMaxLength] : error;
        }

        return moved;
    }

    // Only a planned post moves: a post published, failed or tried stays as it is.
    private Result Move(PostStatus status, DateTime utcNow)
    {
        if (Status != PostStatus.Planned)
        {
            return Result.Failure(DiffusionPostErrors.NotPlanned(Status));
        }

        Status = status;
        UpdatedOnUtc = utcNow;
        return Result.Success();
    }
}
