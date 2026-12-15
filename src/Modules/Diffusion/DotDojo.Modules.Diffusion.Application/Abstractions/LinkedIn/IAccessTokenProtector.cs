namespace DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;

/// <summary>
/// Chiffre le jeton d'accès avant qu'il n'aille en base, et le déchiffre au moment de publier. L'infrastructure le fait
/// avec ASP.NET Core Data Protection, des clés gardées en base.
/// </summary>
public interface IAccessTokenProtector
{
    /// <summary>Le jeton chiffré, à enregistrer.</summary>
    string Protect(string accessToken);

    /// <summary>Le jeton en clair, ou null quand il ne se déchiffre plus (clés perdues, texte altéré).</summary>
    string? Unprotect(string protectedAccessToken);
}
