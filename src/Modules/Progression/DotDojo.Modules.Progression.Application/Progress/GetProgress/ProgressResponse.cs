namespace DotDojo.Modules.Progression.Application.Progress.GetProgress;

/// <summary>La progression d'un apprenant, telle que la page Progression l'affiche.</summary>
public sealed record ProgressResponse(
    Guid LearnerId,
    int KatasCompleted,
    IReadOnlyList<ThemeProgressResponse> Themes,
    IReadOnlyList<QuestionToReviewResponse> ToReview);

/// <summary>
/// Le bilan d'un thème : toutes les réponses comptent dans le score, seules les 20 dernières dans la préparation ;
/// la ceinture suit la part des points du thème maîtrisés (ADR 0010). <paramref name="Belt"/> vaut White, Yellow,
/// Green, Blue, Brown ou Black.
/// </summary>
public sealed record ThemeProgressResponse(
    string ThemeCode,
    int Answered,
    int Correct,
    int ReadinessPercent,
    int MasteredPercent,
    string Belt);

/// <summary>Une question dont la dernière réponse était fausse.</summary>
public sealed record QuestionToReviewResponse(string QuestionId, string ThemeCode, DateTime LastAnsweredOnUtc);
