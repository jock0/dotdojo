using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Domain.Katas;

/// <summary>
/// Une série courte de questions sur un thème : en kata, chaque réponse est corrigée aussitôt et la série se termine à
/// la dernière question.
/// </summary>
public sealed class QuizSession : Entity
{
    /// <summary>Le plus petit nombre de questions d'une session.</summary>
    public const int MinQuestions = 1;
    /// <summary>Le plus grand nombre de questions d'une session.</summary>
    public const int MaxQuestions = 50;

    private List<string> _questionIds = [];
    private readonly List<SessionAnswer> _answers = [];

    private QuizSession()
    {
    }

    /// <summary>L'identifiant de la session, dans l'adresse du kata ou de l'examen.</summary>
    public Guid Id { get; private set; }

    /// <summary>Kata ou examen.</summary>
    public SessionMode Mode { get; private set; }

    /// <summary>Le thème des questions tirées.</summary>
    public string ThemeCode { get; private set; } = string.Empty;

    /// <summary>Le niveau choisi au démarrage (<c>Junior</c> à <c>Expert</c>), ou nul pour tous les niveaux.</summary>
    public string? Level { get; private set; }

    /// <summary>
    /// Identifiant anonyme tiré par le navigateur de l'apprenant (ADR 0007) ; nul quand l'apprenant ne veut pas de
    /// progression : le kata se joue, mais rien n'est retenu.
    /// </summary>
    public Guid? LearnerId { get; private set; }

    /// <summary>Les questions de la session, dans l'ordre où elles sont posées.</summary>
    public IReadOnlyList<string> QuestionIds => _questionIds;

    /// <summary>Les réponses données, dans l'ordre où elles l'ont été.</summary>
    public IReadOnlyList<SessionAnswer> Answers => _answers;

    /// <summary>L'heure UTC du démarrage.</summary>
    public DateTime StartedOnUtc { get; private set; }

    /// <summary>L'heure UTC de la fin, nulle tant que la session court.</summary>
    public DateTime? CompletedOnUtc { get; private set; }

    /// <summary>
    /// En examen, l'heure de fin, fixée et stockée côté serveur au démarrage ; le minuteur affiché n'en est que le
    /// reflet. Nulle pour un kata.
    /// </summary>
    public DateTime? EndsAtUtc { get; private set; }

    /// <summary>Vrai une fois la session terminée.</summary>
    public bool IsCompleted => CompletedOnUtc is not null;

    /// <summary>Le nombre de bonnes réponses ; en examen, il n'est montré qu'à la fin.</summary>
    public int CorrectCount => _answers.Count(a => a.IsCorrect);

    /// <summary>La prochaine question à poser, ou nul quand toutes ont reçu une réponse.</summary>
    public string? NextQuestionId => _questionIds.FirstOrDefault(id => _answers.All(a => a.QuestionId != id));

    /// <summary>Les questions dont la réponse était fausse, dans l'ordre où elles ont été répondues.</summary>
    public IReadOnlyList<string> WrongQuestionIds => [.. _answers.Where(a => !a.IsCorrect).Select(a => a.QuestionId)];

    /// <summary>Démarre un kata sur les questions tirées, corrigé à chaque réponse.</summary>
    public static Result<QuizSession> StartKata(
        string themeCode,
        IReadOnlyList<string> questionIds,
        DateTime startedOnUtc,
        Guid? learnerId = null,
        string? level = null) =>
        Start(SessionMode.Kata, themeCode, questionIds, startedOnUtc, null, learnerId, level);

    /// <summary>Démarre un examen : l'heure de fin est fixée maintenant, à partir de la durée.</summary>
    public static Result<QuizSession> StartExam(
        string themeCode,
        IReadOnlyList<string> questionIds,
        DateTime startedOnUtc,
        TimeSpan duration,
        Guid? learnerId = null,
        string? level = null) =>
        Start(SessionMode.Exam, themeCode, questionIds, startedOnUtc, startedOnUtc + duration, learnerId, level);

    /// <summary>Vrai pour un examen dont l'heure de fin est passée sans qu'il ait été terminé.</summary>
    public bool IsExpiredAt(DateTime nowUtc) => Mode == SessionMode.Exam && !IsCompleted && nowUtc > EndsAtUtc;

    private static Result<QuizSession> Start(
        SessionMode mode,
        string themeCode,
        IReadOnlyList<string> questionIds,
        DateTime startedOnUtc,
        DateTime? endsAtUtc,
        Guid? learnerId,
        string? level)
    {
        ArgumentNullException.ThrowIfNull(questionIds);

        if (questionIds.Count < MinQuestions)
        {
            return Result.Failure<QuizSession>(KataErrors.NoQuestions(themeCode));
        }

        if (questionIds.Count > MaxQuestions || questionIds.Distinct(StringComparer.Ordinal).Count() != questionIds.Count)
        {
            return Result.Failure<QuizSession>(KataErrors.InvalidQuestionSet);
        }

        return new QuizSession
        {
            Id = Guid.NewGuid(),
            Mode = mode,
            ThemeCode = themeCode,
            Level = level,
            LearnerId = learnerId,
            _questionIds = [.. questionIds],
            StartedOnUtc = startedOnUtc,
            EndsAtUtc = endsAtUtc
        };
    }

    /// <summary>Reporte une question en fin de kata ; passer la seule question restante ne change rien.</summary>
    public Result Skip(string questionId)
    {
        if (Mode != SessionMode.Kata)
        {
            return Result.Failure(KataErrors.WrongMode(Id));
        }

        if (IsCompleted)
        {
            return Result.Failure(KataErrors.AlreadyCompleted(Id));
        }

        if (!_questionIds.Contains(questionId))
        {
            return Result.Failure(KataErrors.QuestionNotInSession(questionId));
        }

        if (_answers.Any(a => a.QuestionId == questionId))
        {
            return Result.Failure(KataErrors.AlreadyAnswered(questionId));
        }

        _questionIds.Remove(questionId);
        _questionIds.Add(questionId);

        return Result.Success();
    }

    /// <summary>Enregistre et corrige une réponse ; répondre à la dernière question termine la session.</summary>
    public Result<SessionAnswer> Answer(SessionQuestion question, IReadOnlyCollection<string> selectedKeys, DateTime answeredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(selectedKeys);

        if (Mode != SessionMode.Kata)
        {
            return Result.Failure<SessionAnswer>(KataErrors.WrongMode(Id));
        }

        if (IsCompleted)
        {
            return Result.Failure<SessionAnswer>(KataErrors.AlreadyCompleted(Id));
        }

        if (!_questionIds.Contains(question.Id))
        {
            return Result.Failure<SessionAnswer>(KataErrors.QuestionNotInSession(question.Id));
        }

        if (_answers.Any(a => a.QuestionId == question.Id))
        {
            return Result.Failure<SessionAnswer>(KataErrors.AlreadyAnswered(question.Id));
        }

        if (selectedKeys.Count == 0 || selectedKeys.Any(k => question.Options.All(o => o.Key != k)))
        {
            return Result.Failure<SessionAnswer>(KataErrors.InvalidSelection(question.Id));
        }

        var answer = new SessionAnswer(
            question.Id,
            question.ThemeCode,
            [.. selectedKeys.Order(StringComparer.Ordinal)],
            question.IsCorrect(selectedKeys),
            answeredOnUtc);

        _answers.Add(answer);
        Raise(new QuestionAnsweredDomainEvent(Id, LearnerId, answer.QuestionId, answer.ThemeCode, answer.IsCorrect));

        if (_answers.Count == _questionIds.Count)
        {
            CompletedOnUtc = answeredOnUtc;
            Raise(new QuizCompletedDomainEvent(Id));
        }

        return answer;
    }

    /// <summary>
    /// Enregistre la réponse d'examen à une question, ou la remplace : on peut changer d'avis jusqu'à la fin, et une
    /// sélection vide efface la réponse. Après l'heure de fin, la réponse est refusée, quoi qu'affiche l'écran.
    /// </summary>
    public Result RecordExamAnswer(SessionQuestion question, IReadOnlyCollection<string> selectedKeys, DateTime answeredOnUtc)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(selectedKeys);

        if (Mode != SessionMode.Exam)
        {
            return Result.Failure(KataErrors.WrongMode(Id));
        }

        if (IsCompleted)
        {
            return Result.Failure(KataErrors.AlreadyCompleted(Id));
        }

        if (answeredOnUtc > EndsAtUtc)
        {
            return Result.Failure(KataErrors.Expired(Id));
        }

        if (!_questionIds.Contains(question.Id))
        {
            return Result.Failure(KataErrors.QuestionNotInSession(question.Id));
        }

        if (selectedKeys.Any(k => question.Options.All(o => o.Key != k)))
        {
            return Result.Failure(KataErrors.InvalidSelection(question.Id));
        }

        _answers.RemoveAll(a => a.QuestionId == question.Id);
        if (selectedKeys.Count == 0)
        {
            return Result.Success();
        }

        _answers.Add(new SessionAnswer(
            question.Id,
            question.ThemeCode,
            [.. selectedKeys.Order(StringComparer.Ordinal)],
            question.IsCorrect(selectedKeys),
            answeredOnUtc));

        return Result.Success();
    }

    /// <summary>
    /// Termine un examen, à la demande ou à l'expiration : les réponses partent alors vers la progression, une question
    /// sans réponse compte comme fausse. Un examen fini en retard est daté de son heure de fin.
    /// </summary>
    public Result Finish(DateTime nowUtc)
    {
        if (Mode != SessionMode.Exam)
        {
            return Result.Failure(KataErrors.WrongMode(Id));
        }

        if (IsCompleted)
        {
            return Result.Failure(KataErrors.AlreadyCompleted(Id));
        }

        CompletedOnUtc = nowUtc > EndsAtUtc ? EndsAtUtc : nowUtc;

        foreach (SessionAnswer answer in _answers)
        {
            Raise(new QuestionAnsweredDomainEvent(Id, LearnerId, answer.QuestionId, answer.ThemeCode, answer.IsCorrect));
        }

        Raise(new QuizCompletedDomainEvent(Id));

        return Result.Success();
    }
}
