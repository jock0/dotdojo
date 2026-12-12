using DotDojo.Common.Domain;

namespace DotDojo.Modules.Sessions.Domain.Questions;

/// <summary>
/// La copie locale d'une question de la banque, alimentée par les événements de Questions (ADR 0002) ; elle ne revient
/// jamais à une version plus ancienne.
/// </summary>
public sealed class SessionQuestion : Entity
{
    private List<SessionOption> _options = [];

    private SessionQuestion()
    {
    }

    /// <summary>L'identifiant de la question dans la banque.</summary>
    public string Id { get; private set; } = string.Empty;

    /// <summary>La dernière version reçue.</summary>
    public int Version { get; private set; }

    /// <summary>Le thème de la question.</summary>
    public string ThemeCode { get; private set; } = string.Empty;

    /// <summary>La difficulté, de Junior à Expert.</summary>
    public string Level { get; private set; } = string.Empty;

    /// <summary>Vrai si plusieurs réponses sont attendues.</summary>
    public bool HasSeveralAnswers { get; private set; }

    /// <summary>L'énoncé, en anglais et en français.</summary>
    public Text Statement { get; private set; } = null!;

    /// <summary>Les réponses possibles, repérées par leur lettre.</summary>
    public IReadOnlyList<SessionOption> Options => _options;

    /// <summary>Les lettres des bonnes réponses, jamais montrées avant la correction.</summary>
    public IReadOnlyList<string> CorrectKeys { get; private set; } = [];

    /// <summary>L'explication affichée avec la correction.</summary>
    public Text Explanation { get; private set; } = null!;

    /// <summary>Vrai si la question peut être tirée dans une nouvelle session.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Ajoute une question à la copie, active.</summary>
    public static SessionQuestion Create(SessionQuestionContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var question = new SessionQuestion { Id = content.Id };
        question.Apply(content);

        return question;
    }

    /// <summary>
    /// Applique une version plus récente ; une version égale ou plus ancienne (message rejoué ou en retard) est
    /// ignorée.
    /// </summary>
    public bool Update(SessionQuestionContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        if (content.Version <= Version)
        {
            return false;
        }

        Apply(content);
        return true;
    }

    /// <summary>Retire la question des nouveaux katas ; les katas déjà commencés gardent leurs questions.</summary>
    public bool Retire(int version)
    {
        if (version < Version || !IsActive)
        {
            return false;
        }

        Version = version;
        IsActive = false;
        return true;
    }

    /// <summary>
    /// Une sélection est juste si elle contient exactement les bonnes réponses, dans n'importe quel ordre.
    /// </summary>
    public bool IsCorrect(IReadOnlyCollection<string> selectedKeys) =>
        selectedKeys.Count == CorrectKeys.Count && CorrectKeys.All(selectedKeys.Contains);

    private void Apply(SessionQuestionContent content)
    {
        Version = content.Version;
        ThemeCode = content.ThemeCode;
        Level = content.Level;
        HasSeveralAnswers = content.HasSeveralAnswers;
        Statement = content.Statement;
        _options = [.. content.Options];
        CorrectKeys = [.. content.CorrectKeys];
        Explanation = content.Explanation;
        IsActive = true;
    }
}
