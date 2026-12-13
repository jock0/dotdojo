using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Progression.Application.Questions.UpsertQuestion;

/// <summary>Ajoute une question à la copie locale de la banque, ou applique une version plus récente.</summary>
public sealed record UpsertQuestionCommand(string QuestionId, int Version, string ThemeCode, string Level) : ICommand;
