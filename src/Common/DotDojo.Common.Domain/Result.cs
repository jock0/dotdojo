using System.Diagnostics.CodeAnalysis;

namespace DotDojo.Common.Domain;

/// <summary>Le succès ou l'échec d'une opération, sans exception : l'appelant lit l'erreur et décide.</summary>
public class Result
{
    /// <summary>Un résultat ; un succès ne porte pas d'erreur, un échec en porte une.</summary>
    public Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None ||
            !isSuccess && error == Error.None)
        {
            throw new ArgumentException("Invalid error", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    /// <summary>Vrai si l'opération a réussi.</summary>
    public bool IsSuccess { get; }

    /// <summary>Vrai si l'opération a échoué ; l'erreur dit pourquoi.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>L'erreur d'un échec, ou Error.None pour un succès.</summary>
    public Error Error { get; }

    /// <summary>Un succès sans valeur.</summary>
    public static Result Success() => new(true, Error.None);

    /// <summary>Un succès avec sa valeur.</summary>
    public static Result<TValue> Success<TValue>(TValue value) =>
        new(value, true, Error.None);

    /// <summary>Un échec avec son erreur.</summary>
    public static Result Failure(Error error) => new(false, error);

    /// <summary>Un échec avec son erreur, là où une valeur était attendue.</summary>
    public static Result<TValue> Failure<TValue>(Error error) =>
        new(default, false, error);
}

/// <summary>Le succès d'une opération avec sa valeur, ou son échec avec l'erreur.</summary>
public class Result<TValue> : Result
{
    /// <summary>Un résultat avec sa valeur en cas de succès.</summary>
    public Result(TValue? value, bool isSuccess, Error error)
        : base(isSuccess, error)
    {
        Value = value!;
    }

    /// <summary>La valeur d'un succès ; la lire sur un échec lève une exception.</summary>
    [NotNull]
    public TValue Value
    {
        get => IsSuccess
            ? field!
            : throw new InvalidOperationException("The value of a failure result can't be accessed.");
        private init;
    }

    /// <summary>Une valeur devient un succès ; une valeur nulle, l'échec Error.NullValue.</summary>
    public static implicit operator Result<TValue>(TValue? value) =>
        value is not null ? Success(value) : Failure<TValue>(Error.NullValue);

    /// <summary>Un échec de validation, construit par le comportement de validation de MediatR.</summary>
    public static Result<TValue> ValidationFailure(Error error) =>
        new(default, false, error);
}
