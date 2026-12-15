using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Questions.Application.Answers.AnswerQuestionOfTheDay;
using DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;

namespace DotDojo.Modules.Questions.Application.Answers.GetQuestionOfTheDayStats;

/// <summary>
/// Ce que montre la section « Qui répond, et d'où ? » de la page Question du jour : les réponses des derniers jours,
/// par jour et par source, la question la plus ratée, et le compte du jour, sans le détail par réponse.
/// </summary>
/// <param name="Days">Le nombre de jours, aujourd'hui compris, de 1 à <see cref="MaxDays"/>.</param>
public sealed record GetQuestionOfTheDayStatsQuery(int Days) : IQuery<QuestionOfTheDayStatsResponse>
{
    /// <summary>La plus longue période demandable.</summary>
    public const int MaxDays = 30;
}

/// <summary>Les totaux du compteur anonyme sur une période qui finit aujourd'hui.</summary>
/// <param name="From">Le premier jour UTC de la période.</param>
/// <param name="To">Le dernier jour, aujourd'hui (UTC).</param>
/// <param name="Today">La question du jour et ses réponses d'aujourd'hui.</param>
/// <param name="Answers">Les réponses de la période.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
/// <param name="Days">Les réponses de chaque jour, du plus ancien à aujourd'hui.</param>
/// <param name="Sources">Les réponses par site et par canal, du plus actif au moins actif.</param>
/// <param name="Sites">Le nombre de sources externes : toutes sauf la page de DotDojo (sites, <c>linkedin</c>, <c>autre</c>).</param>
/// <param name="MostMissed">La question la moins réussie de la période, s'il y a eu des réponses.</param>
public sealed record QuestionOfTheDayStatsResponse(
    DateOnly From,
    DateOnly To,
    TodayResponse Today,
    int Answers,
    int Correct,
    IReadOnlyList<DayCountResponse> Days,
    IReadOnlyList<SourceCountResponse> Sources,
    int Sites,
    MostMissedResponse? MostMissed);

/// <summary>La question du jour et ses réponses d'aujourd'hui.</summary>
/// <param name="Day">Aujourd'hui (UTC).</param>
/// <param name="QuestionId">La question du jour, nulle tant que la banque est vide.</param>
/// <param name="ThemeCode">Son thème, pour le lien vers un kata.</param>
/// <param name="Answers">Les réponses d'aujourd'hui.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
/// <param name="Sources">Ces réponses par site, tous canaux confondus, du plus actif au moins actif.</param>
public sealed record TodayResponse(
    DateOnly Day,
    string? QuestionId,
    string? ThemeCode,
    int Answers,
    int Correct,
    IReadOnlyList<SiteCountResponse> Sources);

/// <summary>Les réponses d'un jour.</summary>
/// <param name="Day">Le jour UTC.</param>
/// <param name="Answers">Les réponses comptées.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
public sealed record DayCountResponse(DateOnly Day, int Answers, int Correct);

/// <summary>Les réponses d'une source, par un canal.</summary>
/// <param name="Source">Le site, ou <c>autre</c>.</param>
/// <param name="Channel">La page, le widget ou un lien : <c>Page</c>, <c>Widget</c>, <c>Link</c>.</param>
/// <param name="Answers">Les réponses comptées.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
public sealed record SourceCountResponse(string Source, string Channel, int Answers, int Correct);

/// <summary>La question la plus ratée de la période.</summary>
/// <param name="QuestionId">La question.</param>
/// <param name="Statement">Son énoncé, en anglais et en français.</param>
/// <param name="Answers">Ses réponses de la période.</param>
/// <param name="Correct">Les bonnes réponses parmi elles.</param>
public sealed record MostMissedResponse(string QuestionId, QuestionOfTheDayText Statement, int Answers, int Correct);
