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

/// <summary>
/// Un kata tel que l'écran l'affiche : avancement, score, prochaine question et réponses données ; non compté en mode
/// libre.
/// </summary>
public sealed record KataView(
    Guid Id,
    string ThemeCode,
    string? Level,
    int QuestionCount,
    int AnsweredCount,
    int CorrectCount,
    bool IsCompleted,
    QuestionView? NextQuestion,
    IReadOnlyList<KataAnswerView> Answers,
    bool Counted = true);

/// <summary>Une réponse du kata dans la liste du bilan : l'énoncé et le niveau de la question, juste ou à revoir.</summary>
public sealed record KataAnswerView(string QuestionId, Text Statement, bool IsCorrect, string Level = "");

/// <summary>
/// Une question telle qu'on la montre avant la réponse : jamais ses bonnes réponses, seulement leur nombre
/// (<paramref name="AnswerCount"/>), affiché pour une question à plusieurs réponses. <paramref name="ThemeCode"/>
/// (<c>dotnet.efcore</c>) n'est rempli que pour la question du jour, dont l'image et le post LinkedIn nomment le thème.
/// </summary>
public sealed record QuestionView(
    string Id,
    string Level,
    bool HasSeveralAnswers,
    int AnswerCount,
    Text Statement,
    IReadOnlyList<OptionView> Options,
    string ThemeCode = "");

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
/// Un examen tel que l'écran l'affiche : le temps restant selon le serveur (nul sans chrono), les questions avec la
/// réponse choisie, et le score une fois terminé. Pour un examen de grade, la ceinture visée et, à la fin, la réussite.
/// </summary>
public sealed record ExamView(
    Guid Id,
    string ThemeCode,
    string? Level,
    int? RemainingSeconds,
    bool IsCompleted,
    int QuestionCount,
    int? CorrectCount,
    IReadOnlyList<ExamQuestionView> Questions,
    string? Grade = null,
    bool? Passed = null);

/// <summary>Une question d'examen : la question, la réponse choisie, et la correction une fois l'examen terminé.</summary>
public sealed record ExamQuestionView(
    QuestionView Question,
    IReadOnlyList<string> SelectedKeys,
    AnswerView? Correction,
    string ThemeCode = "");

/// <summary>
/// La progression affichée par la page Progression : la ceinture (White à Black), la maîtrise par famille et par thème,
/// les cinq grades (ADR 0011) et les questions à revoir.
/// </summary>
public sealed record ProgressView(
    int KatasCompleted,
    IReadOnlyList<ThemeProgressView> Themes,
    IReadOnlyList<ReviewView> ToReview,
    string Belt = "White",
    IReadOnlyList<FamilyMasteryView>? Families = null,
    IReadOnlyList<GradeView>? Grades = null);

/// <summary>
/// Le bilan d'un thème sur la page Progression : préparation, et maîtrise (part des points maîtrisés, et questions
/// maîtrisées sur celles du thème).
/// </summary>
public sealed record ThemeProgressView(
    string ThemeCode,
    int Answered,
    int Correct,
    int ReadinessPercent,
    int MasteredPercent,
    int MasteredQuestions = 0,
    int Questions = 0);

/// <summary>La maîtrise d'une famille (Language, Data, Architecture, Practices, Scrum), en points et en questions.</summary>
public sealed record FamilyMasteryView(string Family, int MasteredPercent, int MasteredQuestions = 0, int Questions = 0);

/// <summary>
/// Un grade : State vaut Earned, Next, Later ou Soon. Pour Next, la préparation (taux de réussite récent par famille,
/// pondéré), le seuil, le repassage possible, les thèmes à travailler en priorité et les familles qui ont moins de
/// 5 réponses aux niveaux de l'examen.
/// </summary>
public sealed record GradeView(
    string Grade,
    string State,
    int PassPercent,
    int ReadinessPercent,
    bool Ready,
    DateTime? RetakeAvailableOnUtc,
    IReadOnlyList<string> PriorityThemes,
    IReadOnlyList<string>? FamiliesNeedingAnswers = null,
    IReadOnlyList<FamilyReadinessView>? Families = null);

/// <summary>
/// La préparation d'une famille au prochain grade : poids, réponses récentes aux niveaux de l'examen (au plus 20), taux
/// de réussite (0 sous 5 réponses).
/// </summary>
public sealed record FamilyReadinessView(string Family, int Weight, int Answers, int Percent);

/// <summary>Une question à revoir sur la page Progression, avec son énoncé quand il est connu.</summary>
public sealed record ReviewView(string QuestionId, string ThemeCode, DateTime LastAnsweredOnUtc, Text? Statement);

/// <summary>
/// Le compteur anonyme de la question du jour sur les derniers jours : la question d'aujourd'hui et ses réponses, puis
/// les réponses par jour et par source, et la question la plus ratée. Une seule lecture, la même que
/// <c>GET /api/widget/stats</c> : la carte du jour, les tuiles et le tableau montrent les mêmes réponses.
/// </summary>
public sealed record QuestionOfTheDayStatsView(
    DateOnly Today,
    string? QuestionId,
    string? ThemeCode,
    int TodayAnswers,
    int TodayCorrect,
    IReadOnlyList<SiteCountView> TodaySources,
    int Answers,
    int Correct,
    IReadOnlyList<DayCountView> Days,
    IReadOnlyList<SourceCountView> Sources,
    int Sites,
    MostMissedView? MostMissed)
{
    /// <summary>Un compteur sans réponse, quand les totaux ne sont pas lisibles.</summary>
    public static QuestionOfTheDayStatsView Empty(DateOnly today) => new(today, null, null, 0, 0, [], 0, 0, [], [], 0, null);
}

/// <summary>Les réponses d'aujourd'hui venues d'un site (ou <c>autre</c>), tous canaux confondus.</summary>
public sealed record SiteCountView(string Source, int Answers, int Correct);

/// <summary>Les réponses d'un jour, pour le graphique « Réponses par jour ».</summary>
public sealed record DayCountView(DateOnly Day, int Answers, int Correct);

/// <summary>Les réponses d'une source (un site, ou <c>autre</c>) par un canal : <c>Page</c>, <c>Widget</c>, <c>Link</c>.</summary>
public sealed record SourceCountView(string Source, string Channel, int Answers, int Correct);

/// <summary>La question la moins réussie de la période, avec son énoncé.</summary>
public sealed record MostMissedView(string QuestionId, Text Statement, int Answers, int Correct);

/// <summary>Les deux langues de l'interface ; l'anglais se lit dans l'adresse (<c>/en/…</c>).</summary>
public static class Languages
{
    /// <summary>Le français, langue par défaut du site.</summary>
    public const string French = "fr";
    /// <summary>L'anglais, sous /en dans l'adresse.</summary>
    public const string English = "en";
}
