namespace DotDojo.Modules.Sessions.Domain.Katas;

/// <summary>
/// Une réponse donnée pendant une session, corrigée au moment où elle a été donnée ; en examen, la correction reste
/// cachée jusqu'à la fin.
/// </summary>
public sealed record SessionAnswer(
    string QuestionId,
    string ThemeCode,
    IReadOnlyList<string> SelectedKeys,
    bool IsCorrect,
    DateTime AnsweredOnUtc);

/// <summary>La façon de jouer une session : en kata, corrigé à chaque question, ou en examen chronométré.</summary>
public enum SessionMode
{
    /// <summary>Entraînement : une courte série sur un thème, chaque réponse corrigée aussitôt.</summary>
    Kata = 1,

    /// <summary>Examen : une durée fixée au départ, des réponses modifiables jusqu'à la fin, la correction à la fin.</summary>
    Exam = 2
}
