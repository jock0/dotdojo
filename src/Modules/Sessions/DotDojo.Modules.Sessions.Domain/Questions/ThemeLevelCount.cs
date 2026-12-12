namespace DotDojo.Modules.Sessions.Domain.Questions;

/// <summary>Le nombre de questions actives d'un thème à un niveau donné.</summary>
public sealed record ThemeLevelCount(string ThemeCode, string Level, int Count);
