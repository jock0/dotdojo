namespace DotDojo.Common.Domain;

/// <summary>Une erreur attendue, avec un code stable et un message, renvoyée au lieu d'une exception.</summary>
public record Error
{
    /// <summary>L'absence d'erreur, portée par un résultat en succès.</summary>
    public static readonly Error None = new(string.Empty, string.Empty, ErrorType.Failure);
    /// <summary>Une valeur nulle là où une valeur était attendue.</summary>
    public static readonly Error NullValue = new(
        "General.Null",
        "Null value was provided",
        ErrorType.Failure);

    /// <summary>Une erreur de code, de message et de nature donnés.</summary>
    public Error(string code, string description, ErrorType type)
    {
        Code = code;
        Description = description;
        Type = type;
    }

    /// <summary>Le code stable de l'erreur (Katas.NotFound…), que l'interface traduit.</summary>
    public string Code { get; }

    /// <summary>Le message, en anglais, pour les journaux et les développeurs.</summary>
    public string Description { get; }

    /// <summary>La nature de l'erreur, qui fixe le code HTTP.</summary>
    public ErrorType Type { get; }

    /// <summary>Une erreur inattendue (500).</summary>
    public static Error Failure(string code, string description) =>
        new(code, description, ErrorType.Failure);

    /// <summary>Une ressource absente (404).</summary>
    public static Error NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    /// <summary>Une demande refusée par une règle (400).</summary>
    public static Error Problem(string code, string description) =>
        new(code, description, ErrorType.Problem);

    /// <summary>Une demande en conflit avec l'état actuel (409).</summary>
    public static Error Conflict(string code, string description) =>
        new(code, description, ErrorType.Conflict);
}
