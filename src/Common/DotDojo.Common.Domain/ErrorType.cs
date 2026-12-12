namespace DotDojo.Common.Domain;

/// <summary>La nature d'une erreur ; elle décide du code HTTP renvoyé (400, 404, 409, 500).</summary>
public enum ErrorType
{
    /// <summary>Une erreur inattendue : 500.</summary>
    Failure = 0,
    /// <summary>Des règles de validation enfreintes : 400, avec la liste des erreurs.</summary>
    Validation = 1,
    /// <summary>Une règle métier enfreinte : 400.</summary>
    Problem = 2,
    /// <summary>Une ressource introuvable : 404.</summary>
    NotFound = 3,
    /// <summary>Un conflit avec l'état actuel : 409.</summary>
    Conflict = 4
}
