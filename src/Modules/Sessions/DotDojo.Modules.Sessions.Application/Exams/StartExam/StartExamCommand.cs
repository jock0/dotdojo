using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Exams.StartExam;

/// <summary>
/// Démarre un examen chronométré de <paramref name="QuestionCount"/> questions tirées au hasard dans un thème, d'un
/// seul niveau si <paramref name="Level"/> est donné ; l'heure de fin est fixée côté serveur, à 90 secondes par question
/// tirée au plus, sans dépasser <paramref name="DurationInMinutes"/>.
/// </summary>
public sealed record StartExamCommand(
    string ThemeCode,
    Guid? LearnerId = null,
    string? Level = null,
    int QuestionCount = StartExamCommand.DefaultQuestionCount,
    int DurationInMinutes = StartExamCommand.DefaultDurationInMinutes)
    : ICommand<Guid>
{
    /// <summary>Le nombre de questions d'un examen quand rien n'est précisé.</summary>
    public const int DefaultQuestionCount = 20;

    /// <summary>La durée d'un examen quand rien n'est précisée : 90 secondes par question en moyenne.</summary>
    public const int DefaultDurationInMinutes = 30;
}
