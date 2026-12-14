using DotDojo.Common.Domain;
using DotDojo.Common.Domain.Grades;

namespace DotDojo.Modules.Sessions.Domain.Katas;

/// <summary>
/// Ce qui peut empêcher de démarrer un kata ou d'y répondre : thème sans question, question déjà répondue, kata
/// terminé…
/// </summary>
public static class KataErrors
{
    /// <summary>Aucune session ne porte cet identifiant.</summary>
    public static Error NotFound(Guid sessionId) => Error.NotFound(
        "Katas.NotFound",
        $"The kata '{sessionId}' was not found");

    /// <summary>Le thème n'a pas de question active, au niveau demandé s'il y en a un.</summary>
    public static Error NoQuestions(string themeCode) => Error.NotFound(
        "Katas.NoQuestions",
        $"The theme '{themeCode}' has no question available yet");

    /// <summary>En Mode Dojo, le niveau demandé n'est pas encore ouvert à la ceinture de l'apprenant (ADR 0011).</summary>
    public static Error LevelLocked(string level, Grade unlockedAt) => Error.Conflict(
        "Katas.LevelLocked",
        $"The {level} level opens at the {unlockedAt} belt");

    /// <summary>Le tirage est vide, trop long ou contient un doublon.</summary>
    public static readonly Error InvalidQuestionSet = Error.Problem(
        "Katas.InvalidQuestionSet",
        $"A kata holds {QuizSession.MinQuestions} to {QuizSession.MaxQuestions} distinct questions");

    /// <summary>La session est déjà terminée.</summary>
    public static Error AlreadyCompleted(Guid sessionId) => Error.Conflict(
        "Katas.AlreadyCompleted",
        $"The kata '{sessionId}' is already completed");

    /// <summary>La question ne fait pas partie de la session.</summary>
    public static Error QuestionNotInSession(string questionId) => Error.Problem(
        "Katas.QuestionNotInSession",
        $"The question '{questionId}' is not part of this kata");

    /// <summary>La question a déjà sa réponse dans ce kata.</summary>
    public static Error AlreadyAnswered(string questionId) => Error.Conflict(
        "Katas.AlreadyAnswered",
        $"The question '{questionId}' was already answered in this kata");

    /// <summary>La sélection est vide ou désigne une lettre absente.</summary>
    public static Error InvalidSelection(string questionId) => Error.Problem(
        "Katas.InvalidSelection",
        $"The answer to '{questionId}' must select one or more of its option keys");

    /// <summary>La session n'est pas encore terminée.</summary>
    public static Error NotCompleted(Guid sessionId) => Error.Conflict(
        "Katas.NotCompleted",
        $"The kata '{sessionId}' is not completed yet");

    /// <summary>Le kata n'a plus de question ratée et toujours active.</summary>
    public static Error NothingToReview(Guid sessionId) => Error.Problem(
        "Katas.NothingToReview",
        $"The kata '{sessionId}' has no wrong answer still available to review");

    /// <summary>L'heure de fin de l'examen est passée.</summary>
    public static Error Expired(Guid sessionId) => Error.Conflict(
        "Katas.Expired",
        $"The time of the exam '{sessionId}' is up: answers are no longer accepted");

    /// <summary>L'action ne vaut pas pour ce mode (kata ou examen).</summary>
    public static Error WrongMode(Guid sessionId) => Error.Problem(
        "Katas.WrongMode",
        $"The session '{sessionId}' is not played this way (kata or exam)");

    /// <summary>Une autre réponse a été enregistrée au même moment.</summary>
    public static readonly Error ConcurrentAnswer = Error.Conflict(
        "Katas.ConcurrentAnswer",
        "Another answer was recorded at the same time; reload the kata and try again");
}
