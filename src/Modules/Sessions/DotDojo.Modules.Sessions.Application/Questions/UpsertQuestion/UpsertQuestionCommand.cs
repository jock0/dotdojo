using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.Application.Questions.UpsertQuestion;

/// <summary>Ajoute une question à la copie locale ou la passe à une version plus récente.</summary>
public sealed record UpsertQuestionCommand(SessionQuestionContent Content) : ICommand;
