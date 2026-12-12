using DotDojo.Common.Application.EventBus;

namespace DotDojo.Modules.Sessions.IntegrationEvents;

/// <summary>Publié quand un kata est terminé ; Progression compte les katas terminés de l'apprenant.</summary>
public sealed record QuizCompletedIntegrationEvent(
    Guid Id,
    DateTime OccurredOnUtc,
    Guid SessionId,
    Guid? LearnerId,
    string Mode,
    IReadOnlyList<ThemeScoreModel> Scores,
    TimeSpan Duration)
    : IntegrationEvent(Id, OccurredOnUtc);

/// <summary>Le score d'un kata sur un thème : bonnes réponses sur le total.</summary>
public sealed record ThemeScoreModel(string ThemeCode, int Correct, int Total);
