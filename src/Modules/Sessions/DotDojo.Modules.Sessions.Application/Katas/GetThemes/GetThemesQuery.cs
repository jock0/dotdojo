using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Sessions.Application.Katas.GetThemes;

/// <summary>Les thèmes sur lesquels on peut lancer un kata, avec leur nombre de questions.</summary>
public sealed record GetThemesQuery : IQuery<IReadOnlyList<ThemeResponse>>;

/// <summary>Un thème, son nombre de questions actives, et leur répartition par niveau.</summary>
public sealed record ThemeResponse(
    string ThemeCode,
    int QuestionCount,
    IReadOnlyDictionary<string, int> QuestionCountByLevel);
