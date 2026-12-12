namespace DotDojo.Common.Domain;

/// <summary>Regroupe toutes les règles non respectées par une commande, pour les afficher ensemble.</summary>
public sealed record ValidationError : Error
{
    /// <summary>Regroupe les erreurs données sous le code General.Validation.</summary>
    public ValidationError(Error[] errors)
        : base(
            "General.Validation",
            "One or more validation errors occurred",
            ErrorType.Validation)
    {
        Errors = errors;
    }

    /// <summary>Chaque règle enfreinte, avec son code et son message.</summary>
    public Error[] Errors { get; }

    /// <summary>Regroupe les erreurs des résultats en échec.</summary>
    public static ValidationError FromResults(IEnumerable<Result> results) =>
        new(results.Where(r => r.IsFailure).Select(r => r.Error).ToArray());
}
