namespace DotDojo.Modules.Sessions.Domain.Questions;

/// <summary>Ce que Sessions garde d'une question : ce qu'il faut pour la poser et la corriger, rien de plus.</summary>
public sealed record SessionQuestionContent(
    string Id,
    int Version,
    string ThemeCode,
    string Level,
    bool HasSeveralAnswers,
    Text Statement,
    IReadOnlyList<SessionOption> Options,
    IReadOnlyList<string> CorrectKeys,
    Text Explanation);

/// <summary>Un texte en anglais et en français.</summary>
public sealed record Text(string En, string Fr);

/// <summary>Une réponse possible d'une question de la copie locale, avec sa lettre.</summary>
public sealed record SessionOption(string Key, Text Text)
{
    // For EF Core, which cannot pass a nested complex value (Text) to the constructor.
    private SessionOption()
        : this(string.Empty, new Text(string.Empty, string.Empty))
    {
    }
}
