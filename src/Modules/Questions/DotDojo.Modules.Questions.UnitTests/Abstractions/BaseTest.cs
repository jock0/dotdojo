using DotDojo.Common.Domain;
using DotDojo.Modules.Questions.Domain.Questions;

namespace DotDojo.Modules.Questions.UnitTests.Abstractions;

public abstract class BaseTest
{
    /// <summary>A question that meets every rule; tests derive invalid ones from it with <c>with</c>.</summary>
    protected static QuestionContent ValidContent(QuestionStatus status = QuestionStatus.Published) => new(
        Id: "dotnet.efcore-0001",
        Version: 1,
        ThemeCode: "dotnet.efcore",
        Level: QuestionLevel.Medior,
        Type: QuestionType.SingleAnswer,
        Statement: new LocalizedText("What does AsNoTracking() do?", "Que fait AsNoTracking() ?"),
        Options:
        [
            Option("A", "Caches the results"),
            Option("B", "Skips the change tracker"),
            Option("C", "Enables lazy loading"),
            Option("D", "Creates a stored procedure")
        ],
        CorrectKeys: ["B"],
        Explanation: new LocalizedText("No snapshot is taken, so reads are cheaper.", "Aucun instantané n'est pris."),
        WeakVsSenior: null,
        Source: null,
        Status: status);

    protected static QuestionOption Option(string key, string text) => new(key, new LocalizedText(text, text));

    protected static T AssertDomainEventWasPublished<T>(Entity entity)
        where T : IDomainEvent =>
        entity.DomainEvents.OfType<T>().SingleOrDefault()
        ?? throw new InvalidOperationException($"{typeof(T).Name} was not published");
}
