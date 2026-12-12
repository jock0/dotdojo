using DotDojo.Common.Domain;

namespace DotDojo.Common.Presentation.Results;

/// <summary>Choisit la réponse HTTP selon qu'un résultat est un succès ou une erreur.</summary>
public static class ResultExtensions
{
    /// <summary>Appelle la fonction du succès ou celle de l'échec, selon le résultat.</summary>
    public static TOut Match<TOut>(
        this Result result,
        Func<TOut> onSuccess,
        Func<Result, TOut> onFailure)
    {
        return result.IsSuccess ? onSuccess() : onFailure(result);
    }

    /// <summary>Appelle la fonction du succès avec la valeur, ou celle de l'échec.</summary>
    public static TOut Match<TIn, TOut>(
        this Result<TIn> result,
        Func<TIn, TOut> onSuccess,
        Func<Result<TIn>, TOut> onFailure)
    {
        return result.IsSuccess ? onSuccess(result.Value) : onFailure(result);
    }
}
