using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Questions.Application.Questions.RepublishQuestions;

/// <summary>
/// Republie toute la banque, pour remplir la copie d'un module arrivé après l'import ; les versions déjà connues sont
/// ignorées.
/// </summary>
public sealed record RepublishQuestionsCommand : ICommand<int>;
