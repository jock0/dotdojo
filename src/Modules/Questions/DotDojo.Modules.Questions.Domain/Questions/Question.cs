using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// Une question de QCM, avec ses réponses possibles et son explication ; son identifiant (<c>dotnet.efcore-0001</c>) ne
/// change jamais et chaque modification augmente sa version.
/// </summary>
public sealed class Question : Entity
{
    private List<QuestionOption> _options = [];

    private Question()
    {
    }

    /// <summary>L'identifiant stable (dotnet.efcore-0001), jamais réutilisé.</summary>
    public string Id { get; private set; } = string.Empty;

    /// <summary>La version du contenu ; chaque modification l'augmente.</summary>
    public int Version { get; private set; }

    /// <summary>Le thème de la question (dotnet.efcore…).</summary>
    public string ThemeCode { get; private set; } = string.Empty;

    /// <summary>La difficulté, de Junior à Expert.</summary>
    public QuestionLevel Level { get; private set; }

    /// <summary>Une ou plusieurs bonnes réponses.</summary>
    public QuestionType Type { get; private set; }

    /// <summary>L'énoncé, en anglais et en français.</summary>
    public LocalizedText Statement { get; private set; } = null!;

    /// <summary>Les réponses possibles, de deux à six, repérées par A à F.</summary>
    public IReadOnlyList<QuestionOption> Options => _options;

    /// <summary>Les lettres des bonnes réponses.</summary>
    public IReadOnlyList<string> CorrectKeys { get; private set; } = [];

    /// <summary>Pourquoi la bonne réponse est juste et les autres non.</summary>
    public LocalizedText Explanation { get; private set; } = null!;

    /// <summary>Pour Senior et Expert : la réponse faible et la réponse senior, quand elles sont écrites.</summary>
    public LocalizedText? WeakVsSenior { get; private set; }

    /// <summary>La référence qui appuie la réponse, si elle est donnée.</summary>
    public QuestionSource? Source { get; private set; }

    /// <summary>Brouillon, publiée ou retirée.</summary>
    public QuestionStatus Status { get; private set; }

    /// <summary>Une nouvelle question, après vérification des règles ; publiée, elle lève QuestionPublished.</summary>
    public static Result<Question> Create(QuestionContent content)
    {
        IReadOnlyList<Error> errors = QuestionRules.Check(content);
        if (errors.Count > 0)
        {
            return Result.Failure<Question>(new ValidationError([.. errors]));
        }

        var question = new Question { Id = content.Id, ThemeCode = content.ThemeCode };
        question.Apply(content);

        if (question.Status == QuestionStatus.Published)
        {
            question.Raise(new QuestionPublishedDomainEvent(question.Id, question.Version));
        }

        return question;
    }

    /// <summary>
    /// Remplace le contenu par une version plus récente ; une version égale ou plus ancienne est refusée.
    /// </summary>
    public Result Revise(QuestionContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Id != Id || content.ThemeCode != ThemeCode)
        {
            return Result.Failure(QuestionErrors.IdChanged(Id));
        }

        if (content.Version <= Version)
        {
            return Result.Failure(QuestionErrors.VersionNotIncreased(Id, Version, content.Version));
        }

        IReadOnlyList<Error> errors = QuestionRules.Check(content);
        if (errors.Count > 0)
        {
            return Result.Failure(new ValidationError([.. errors]));
        }

        QuestionStatus previousStatus = Status;
        Apply(content);

        if (Status == QuestionStatus.Published)
        {
            Raise(new QuestionPublishedDomainEvent(Id, Version));
        }
        else if (previousStatus == QuestionStatus.Published)
        {
            Raise(new QuestionRetiredDomainEvent(Id, Version));
        }

        return Result.Success();
    }

    /// <summary>
    /// Annonce de nouveau la version courante, pour qu'un module arrivé après l'import reconstruise sa copie ;
    /// seules les questions publiées sont annoncées.
    /// </summary>
    public bool Republish()
    {
        if (Status != QuestionStatus.Published)
        {
            return false;
        }

        Raise(new QuestionPublishedDomainEvent(Id, Version));
        return true;
    }

    private void Apply(QuestionContent content)
    {
        Version = content.Version;
        Level = content.Level;
        Type = content.Type;
        Statement = content.Statement;
        _options = [.. content.Options];
        CorrectKeys = [.. content.CorrectKeys];
        Explanation = content.Explanation;
        WeakVsSenior = content.WeakVsSenior;
        Source = content.Source;
        Status = content.Status;
    }
}
