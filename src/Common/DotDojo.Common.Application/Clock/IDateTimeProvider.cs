namespace DotDojo.Common.Application.Clock;

/// <summary>L'heure courante, fournie de l'extérieur pour que les tests puissent la fixer.</summary>
public interface IDateTimeProvider
{
    /// <summary>L'heure courante en UTC ; un test la fixe pour vérifier une expiration sans attendre.</summary>
    DateTime UtcNow { get; }
}
