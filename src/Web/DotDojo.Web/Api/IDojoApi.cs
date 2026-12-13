namespace DotDojo.Web.Api;

/// <summary>
/// Ce dont l'interface a besoin de l'application ; l'hôte l'implémente au-dessus des modules, si bien que les
/// composants n'en référencent aucun.
/// </summary>
public interface IDojoApi
{
    /// <summary>Les thèmes jouables, avec leur nombre de questions par niveau.</summary>
    Task<IReadOnlyList<ThemeInfo>> GetThemesAsync(CancellationToken cancellationToken = default);

    /// <summary>Démarre un kata pour cet apprenant ; renvoie son identifiant ou le code d'erreur.</summary>
    Task<ApiResult<Guid>> StartKataAsync(
        string themeCode,
        int questionCount,
        Guid learnerId,
        string? level = null,
        CancellationToken cancellationToken = default);

    /// <summary>L'état d'un kata, sa prochaine question et les réponses données.</summary>
    Task<ApiResult<KataView>> GetKataAsync(Guid kataId, CancellationToken cancellationToken = default);

    /// <summary>Répond à une question du kata et renvoie la correction.</summary>
    Task<ApiResult<AnswerView>> AnswerAsync(
        Guid kataId,
        string questionId,
        IReadOnlyList<string> selectedKeys,
        CancellationToken cancellationToken = default);

    /// <summary>Reporte une question en fin de kata.</summary>
    Task<ApiResult<bool>> SkipAsync(Guid kataId, string questionId, CancellationToken cancellationToken = default);

    /// <summary>Démarre un kata avec les questions ratées d'un kata terminé.</summary>
    Task<ApiResult<Guid>> StartReviewAsync(Guid kataId, CancellationToken cancellationToken = default);

    /// <summary>La progression de l'apprenant, avec l'énoncé des questions à revoir.</summary>
    Task<ProgressView> GetProgressAsync(Guid learnerId, CancellationToken cancellationToken = default);

    /// <summary>Démarre un examen au format demandé ; renvoie son identifiant ou le code d'erreur.</summary>
    Task<ApiResult<Guid>> StartExamAsync(
        string themeCode,
        Guid learnerId,
        string? level,
        int questionCount,
        int durationInMinutes,
        CancellationToken cancellationToken = default);

    /// <summary>Démarre l'examen de grade d'une ceinture (Yellow à Black) ; renvoie son identifiant ou le code d'erreur.</summary>
    Task<ApiResult<Guid>> StartGradeExamAsync(
        Guid learnerId,
        string grade,
        CancellationToken cancellationToken = default);

    /// <summary>L'examen, ses questions, le temps restant et, une fois terminé, la correction.</summary>
    Task<ApiResult<ExamView>> GetExamAsync(Guid examId, CancellationToken cancellationToken = default);

    /// <summary>Enregistre, remplace ou efface (sélection vide) une réponse d'examen.</summary>
    Task<ApiResult<bool>> RecordExamAnswerAsync(
        Guid examId,
        string questionId,
        IReadOnlyList<string> selectedKeys,
        CancellationToken cancellationToken = default);

    /// <summary>Termine l'examen ; le terminer une seconde fois ne fait rien.</summary>
    Task<ApiResult<bool>> FinishExamAsync(Guid examId, CancellationToken cancellationToken = default);
}
