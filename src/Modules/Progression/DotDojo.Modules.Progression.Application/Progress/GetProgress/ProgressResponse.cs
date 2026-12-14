namespace DotDojo.Modules.Progression.Application.Progress.GetProgress;

/// <summary>
/// La progression d'un apprenant, telle que la page Progression l'affiche : sa ceinture, sa maîtrise par famille et par
/// thème, l'état des cinq grades (ADR 0011) et les questions à revoir. <paramref name="Belt"/> vaut White, Yellow,
/// Green, Blue, Brown ou Black.
/// </summary>
public sealed record ProgressResponse(
    Guid LearnerId,
    int KatasCompleted,
    string Belt,
    IReadOnlyList<FamilyMasteryResponse> Families,
    IReadOnlyList<ThemeProgressResponse> Themes,
    IReadOnlyList<GradeResponse> Grades,
    IReadOnlyList<QuestionToReviewResponse> ToReview);

/// <summary>
/// Le bilan d'un thème : toutes les réponses comptent dans le score, seules les 20 dernières dans la préparation ; la
/// maîtrise est la part des points du thème dont la dernière réponse est juste, et aussi le nombre de ces questions
/// sur celles du thème.
/// </summary>
public sealed record ThemeProgressResponse(
    string ThemeCode,
    int Answered,
    int Correct,
    int ReadinessPercent,
    int MasteredPercent,
    int MasteredQuestions,
    int Questions);

/// <summary>
/// La maîtrise d'une famille (Language, Data, Architecture, Practices, Scrum), sur tous les niveaux : en points, et en
/// questions maîtrisées sur celles de la famille.
/// </summary>
public sealed record FamilyMasteryResponse(string Family, int MasteredPercent, int MasteredQuestions, int Questions);

/// <summary>
/// Un grade pour cet apprenant. <paramref name="State"/> vaut Earned (acquis), Next (le prochain, ouvert), Later (ouvert,
/// après le prochain) ou Soon (pas encore ouvert). Préparation (taux de réussite récent par famille, pondéré), repassage,
/// thèmes prioritaires et familles sans assez de réponses (moins de 5) ne concernent que Next.
/// </summary>
public sealed record GradeResponse(
    string Grade,
    string State,
    int PassPercent,
    int ReadinessPercent,
    bool Ready,
    DateTime? RetakeAvailableOnUtc,
    IReadOnlyList<string> PriorityThemes,
    IReadOnlyList<string> FamiliesNeedingAnswers,
    IReadOnlyList<FamilyReadinessResponse> Families);

/// <summary>
/// La préparation d'une famille au prochain grade : son poids, ses réponses récentes aux niveaux de l'examen (au plus
/// 20) et leur taux de réussite (0 sous 5 réponses).
/// </summary>
public sealed record FamilyReadinessResponse(string Family, int Weight, int Answers, int Percent);

/// <summary>Une question dont la dernière réponse était fausse.</summary>
public sealed record QuestionToReviewResponse(string QuestionId, string ThemeCode, DateTime LastAnsweredOnUtc);
