namespace DotDojo.Modules.Diffusion.Application.LinkedIn;

/// <summary>Les langues d'un post : celles du site.</summary>
public static class Languages
{
    /// <summary>Le français, par défaut.</summary>
    public const string French = "fr";

    /// <summary>L'anglais.</summary>
    public const string English = "en";

    /// <summary>Vrai pour <c>fr</c> et <c>en</c>.</summary>
    public static bool IsSupported(string? language) => language is French or English;

    /// <summary>La langue elle-même si elle est prise en charge, le français sinon.</summary>
    public static string Of(string? language) => IsSupported(language) ? language! : French;
}
