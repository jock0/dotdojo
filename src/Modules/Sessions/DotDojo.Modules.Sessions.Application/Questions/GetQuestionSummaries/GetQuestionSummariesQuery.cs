using DotDojo.Common.Application.Messaging;
using DotDojo.Modules.Sessions.Application.Katas.GetKata;

namespace DotDojo.Modules.Sessions.Application.Questions.GetQuestionSummaries;

/// <summary>L'énoncé, le thème et le niveau de questions données, par exemple celles à revoir ; jamais la correction.</summary>
public sealed record GetQuestionSummariesQuery(IReadOnlyList<string> QuestionIds)
    : IQuery<IReadOnlyList<QuestionSummaryResponse>>;

/// <summary>Une question résumée : de quoi la reconnaître dans une liste.</summary>
public sealed record QuestionSummaryResponse(string Id, string ThemeCode, string Level, TextResponse Statement);
