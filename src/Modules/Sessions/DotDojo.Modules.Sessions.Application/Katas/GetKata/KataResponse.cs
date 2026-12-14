namespace DotDojo.Modules.Sessions.Application.Katas.GetKata;

/// <summary>
/// Un kata vu de l'écran : avancement, score, prochaine question s'il en reste une, et les réponses déjà données
/// pour le bilan. <paramref name="Counted"/> est faux pour un kata sans apprenant (mode libre) : rien n'en est retenu.
/// </summary>
public sealed record KataResponse(
    Guid SessionId,
    string ThemeCode,
    string? Level,
    int QuestionCount,
    int AnsweredCount,
    int CorrectCount,
    bool IsCompleted,
    KataQuestionResponse? NextQuestion,
    IReadOnlyList<KataAnswerResponse> Answers,
    bool Counted = true);

/// <summary>
/// Une question telle qu'on la pose : énoncé et réponses possibles, sans la correction. <paramref name="AnswerCount"/>
/// dit combien de réponses sont attendues, sans dire lesquelles.
/// </summary>
public sealed record KataQuestionResponse(
    string Id,
    string Level,
    bool HasSeveralAnswers,
    int AnswerCount,
    TextResponse Statement,
    IReadOnlyList<OptionResponse> Options);

/// <summary>
/// Une réponse donnée dans le kata, avec l'énoncé et le niveau de sa question, pour la liste du bilan et la maîtrise
/// du kata.
/// </summary>
public sealed record KataAnswerResponse(string QuestionId, TextResponse Statement, bool IsCorrect, string Level);

/// <summary>Une réponse possible, avec sa lettre et son texte.</summary>
public sealed record OptionResponse(string Key, TextResponse Text);

/// <summary>Un texte en anglais et en français, pour que l'écran choisisse la langue.</summary>
public sealed record TextResponse(string En, string Fr);
