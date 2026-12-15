namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>Le site d'où vient une réponse à la question du jour, et par où elle est arrivée.</summary>
/// <param name="Name">Le site (<c>maconsult.ltd</c>), <c>dotdojo.maconsult.ltd</c> pour la page, ou <c>autre</c>.</param>
/// <param name="Channel">La page, le widget ou un lien.</param>
public sealed record AnswerSource(string Name, AnswerChannel Channel);
