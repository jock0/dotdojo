namespace DotDojo.Modules.Questions.Presentation.Widget;

/// <summary>
/// La section <c>Widget</c> de la configuration, vue du module : les sites autorisés à afficher le widget, ceux dont
/// les réponses gardent le nom (les autres comptent comme <c>autre</c>).
/// </summary>
public sealed class WidgetOptions
{
    /// <summary>Le nom de la section de configuration, partagée avec la CORS de l'hôte.</summary>
    public const string Section = "Widget";

    /// <summary>Les origines autorisées (<c>https://maconsult.ltd</c>), une par entrée.</summary>
    public string[] AllowedOrigins { get; init; } = [];
}
