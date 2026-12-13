namespace DotDojo.Modules.Sessions.Domain.Grades;

/// <summary>Une question tirée pour un examen de grade, avec son thème : la règle de réussite en lit la famille.</summary>
/// <param name="Id">L'identifiant de la question.</param>
/// <param name="ThemeCode">Son thème.</param>
public sealed record DrawnQuestion(string Id, string ThemeCode);
