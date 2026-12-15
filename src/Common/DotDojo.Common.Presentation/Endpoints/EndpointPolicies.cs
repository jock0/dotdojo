namespace DotDojo.Common.Presentation.Endpoints;

/// <summary>
/// Les noms des politiques HTTP qu'un module demande et que l'hôte définit (CORS, cache de sortie, limite d'appels).
/// </summary>
public static class EndpointPolicies
{
    /// <summary>
    /// Les endpoints publics appelés depuis d'autres sites : origines autorisées par la configuration, réponse en
    /// cache, nombre d'appels limité par adresse.
    /// </summary>
    public const string PublicWidget = "PublicWidget";

    /// <summary>
    /// Les réponses envoyées à la question du jour : mêmes origines, aucun cache, une limite d'appels par adresse plus
    /// basse, tenue en mémoire seulement.
    /// </summary>
    public const string PublicWidgetAnswer = "PublicWidgetAnswer";

    /// <summary>Les totaux du compteur de la question du jour : mêmes origines, réponse en cache cinq minutes.</summary>
    public const string PublicWidgetStats = "PublicWidgetStats";

    /// <summary>L'étiquette du cache des totaux, vidé à chaque nouvelle réponse.</summary>
    public const string PublicWidgetStatsTag = "question-of-the-day-stats";
}
