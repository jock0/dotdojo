using System.Globalization;
using DotDojo.Common.Domain;

namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>Les raisons de refuser une réponse à la question du jour.</summary>
public static class AnswerErrors
{
    /// <summary>La réponse ne nomme pas des lettres de la question, ou plusieurs pour une question à réponse unique.</summary>
    public static Error InvalidOption(string questionId) => Error.Problem(
        "QuestionOfTheDay.InvalidOption",
        $"The answer must name the keys of the options of question '{questionId}'");

    /// <summary>La question n'est pas celle de ce jour-là.</summary>
    public static Error NotTheQuestionOfTheDay(string questionId) => Error.Problem(
        "QuestionOfTheDay.NotTheQuestionOfTheDay",
        $"The question '{questionId}' is not the question of that day");

    /// <summary>Le jour n'est ni aujourd'hui ni hier : seule la question en cours se compte.</summary>
    public static Error DayOutOfRange(DateOnly day) => Error.Problem(
        "QuestionOfTheDay.DayOutOfRange",
        $"Only answers to the question of today or yesterday are counted, not {day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
}
