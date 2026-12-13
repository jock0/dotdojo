namespace DotDojo.Web.Api;

/// <summary>
/// Un résultat pour l'écran : une valeur, ou le code de l'erreur (<c>Katas.NoQuestions</c>…), que l'écran traduit.
/// </summary>
public sealed record ApiResult<T>(T? Value, string? Error)
{
    /// <summary>Vrai quand le résultat porte une valeur.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Un résultat qui porte sa valeur.</summary>
    public static ApiResult<T> Success(T value) => new(value, null);

    /// <summary>Un résultat qui porte le code de l'erreur.</summary>
    public static ApiResult<T> Failure(string error) => new(default, error);
}

/// <summary>Un texte en anglais et en français, que l'écran affiche dans la langue choisie.</summary>
public sealed record Text(string En, string Fr)
{
    /// <summary>
    /// Le texte dans la langue demandée ; tant qu'il n'est pas traduit, le français se replie sur l'anglais.
    /// </summary>
    public string In(string language) => language == Languages.French && !string.IsNullOrWhiteSpace(Fr) ? Fr : En;
}

/// <summary>Un thème proposé sur la page Katas, avec son nombre de questions en tout et par niveau.</summary>
public sealed record ThemeInfo(string Code, int QuestionCount, IReadOnlyDictionary<string, int> QuestionCountByLevel)
{
    /// <summary>Le nombre de questions au niveau donné, ou en tout si aucun niveau n'est choisi.</summary>
    public int CountAt(string? level) =>
        level is null ? QuestionCount : QuestionCountByLevel.GetValueOrDefault(level);
}

/// <summary>Un kata tel que l'écran l'affiche : avancement, score, prochaine question et réponses données.</summary>
public sealed record KataView(
    Guid Id,
    string ThemeCode,
    string? Level,
    int QuestionCount,
    int AnsweredCount,
    int CorrectCount,
    bool IsCompleted,
    QuestionView? NextQuestion,
    IReadOnlyList<KataAnswerView> Answers);

/// <summary>Une réponse du kata dans la liste du bilan : l'énoncé de la question, juste ou à revoir.</summary>
public sealed record KataAnswerView(string QuestionId, Text Statement, bool IsCorrect);

/// <summary>Une question telle qu'on la montre avant la réponse : jamais ses bonnes réponses.</summary>
public sealed record QuestionView(
    string Id,
    string Level,
    bool HasSeveralAnswers,
    Text Statement,
    IReadOnlyList<OptionView> Options);

/// <summary>Une réponse possible à l'écran, avec sa lettre.</summary>
public sealed record OptionView(string Key, Text Text);

/// <summary>La correction affichée après une réponse, avec l'explication et le score du kata.</summary>
public sealed record AnswerView(
    bool IsCorrect,
    IReadOnlyList<string> CorrectKeys,
    Text Explanation,
    bool IsKataCompleted,
    int CorrectCount,
    int QuestionCount);

/// <summary>
/// Un examen tel que l'écran l'affiche : le temps restant selon le serveur, les questions avec la réponse choisie, et
/// le score une fois terminé.
/// </summary>
public sealed record ExamView(
    Guid Id,
    string ThemeCode,
    string? Level,
    int RemainingSeconds,
    bool IsCompleted,
    int QuestionCount,
    int? CorrectCount,
    IReadOnlyList<ExamQuestionView> Questions);

/// <summary>Une question d'examen : la question, la réponse choisie, et la correction une fois l'examen terminé.</summary>
public sealed record ExamQuestionView(QuestionView Question, IReadOnlyList<string> SelectedKeys, AnswerView? Correction);

/// <summary>La progression affichée par la page Progression.</summary>
public sealed record ProgressView(
    int KatasCompleted,
    IReadOnlyList<ThemeProgressView> Themes,
    IReadOnlyList<ReviewView> ToReview);

/// <summary>
/// Le bilan d'un thème sur la page Progression : préparation, part des points maîtrisés et ceinture (White, Yellow,
/// Green, Blue, Brown ou Black ; ADR 0010).
/// </summary>
public sealed record ThemeProgressView(
    string ThemeCode,
    int Answered,
    int Correct,
    int ReadinessPercent,
    int MasteredPercent,
    string Belt);

/// <summary>Une question à revoir sur la page Progression, avec son énoncé quand il est connu.</summary>
public sealed record ReviewView(string QuestionId, string ThemeCode, DateTime LastAnsweredOnUtc, Text? Statement);

/// <summary>Les deux langues de l'interface ; l'anglais se lit dans l'adresse (<c>/en/…</c>).</summary>
public static class Languages
{
    /// <summary>Le français, langue par défaut du site.</summary>
    public const string French = "fr";
    /// <summary>L'anglais, sous /en dans l'adresse.</summary>
    public const string English = "en";
}
