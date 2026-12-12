using DotDojo.Common.Domain;

namespace DotDojo.Common.Application.Exceptions;

/// <summary>Une erreur inattendue pendant un cas d'usage, avec le nom de la requête en cause pour le journal.</summary>
public sealed class DotDojoException : Exception
{
    /// <summary>
    /// Crée l'exception pour la requête nommée, avec l'erreur ou l'exception d'origine si elles sont connues.
    /// </summary>
    public DotDojoException(string requestName, Error? error = default, Exception? innerException = default)
        : base("Application exception", innerException)
    {
        RequestName = requestName;
        Error = error;
    }

    /// <summary>Le nom de la requête MediatR en cours quand l'erreur s'est produite.</summary>
    public string RequestName { get; }

    /// <summary>L'erreur attendue qui a tourné court, s'il y en a une.</summary>
    public Error? Error { get; }
}
