using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Questions.Domain.Answers;

namespace DotDojo.Modules.Questions.Application.Answers.AnswerQuestionOfTheDay;

/// <summary>
/// Compte une réponse à la question du jour, sans rien garder de la personne qui répond, et renvoie le détail du jour
/// pour cette question : ce que la page montre une fois la réponse donnée.
/// </summary>
/// <param name="Day">Le jour UTC de la question : aujourd'hui, ou hier pour une page ouverte avant minuit.</param>
/// <param name="QuestionId">La question affichée, qui doit être celle de ce jour-là.</param>
/// <param name="Option">La lettre choisie, ou les lettres séparées par une virgule (<c>A,C</c>).</param>
/// <param name="Source">Le site d'où vient la réponse, déjà résolu par l'endpoint.</param>
public sealed record AnswerQuestionOfTheDayCommand(DateOnly Day, string QuestionId, string? Option, AnswerSource Source)
    : ICommand<QuestionOfTheDayTallyResponse>;

/// <summary>Le détail d'un jour pour la question du jour : réponses, bonnes réponses, par lettre et par site.</summary>
/// <param name="Day">Le jour UTC.</param>
/// <param name="QuestionId">La question.</param>
/// <param name="Answers">Les réponses comptées ce jour-là.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
/// <param name="Options">Le nombre de réponses qui ont choisi chaque lettre.</param>
/// <param name="Sources">Le nombre de réponses de chaque site, du plus actif au moins actif.</param>
public sealed record QuestionOfTheDayTallyResponse(
    DateOnly Day,
    string QuestionId,
    int Answers,
    int Correct,
    IReadOnlyList<KeyCountResponse> Options,
    IReadOnlyList<SiteCountResponse> Sources);

/// <summary>Le nombre de réponses qui ont choisi une lettre.</summary>
/// <param name="Key">La lettre (la clé de l'option, pas sa position à l'écran).</param>
/// <param name="Count">Les réponses qui la contiennent.</param>
public sealed record KeyCountResponse(string Key, int Count);

/// <summary>Les réponses d'un site, tous canaux confondus.</summary>
/// <param name="Source">Le site, ou <c>autre</c>.</param>
/// <param name="Answers">Les réponses comptées.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
public sealed record SiteCountResponse(string Source, int Answers, int Correct);
