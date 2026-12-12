using DotDojo.Common.Domain;
using DotDojo.Modules.Sessions.Domain.Questions;

namespace DotDojo.Modules.Sessions.UnitTests.Abstractions;

public abstract class BaseTest
{
    protected static readonly DateTime Now = new(2026, 12, 10, 20, 30, 0, DateTimeKind.Utc);

    /// <summary>A single-answer question whose correct key is B.</summary>
    protected static SessionQuestionContent Content(string id = "dotnet.efcore-0001", int version = 1, params string[] correct) =>
        new(
            id,
            version,
            "dotnet.efcore",
            "Medior",
            HasSeveralAnswers: correct.Length > 1,
            new Text("What does AsNoTracking() do?", "Que fait AsNoTracking() ?"),
            [Option("A", "Caches results"), Option("B", "Skips the change tracker"), Option("C", "Enables lazy loading")],
            correct.Length == 0 ? ["B"] : correct,
            new Text("No snapshot is taken.", "Aucun instantané n'est pris."));

    protected static SessionQuestion Question(string id = "dotnet.efcore-0001", params string[] correct) =>
        SessionQuestion.Create(Content(id, 1, correct));

    protected static SessionOption Option(string key, string text) => new(key, new Text(text, text));

    protected static T AssertDomainEventWasPublished<T>(Entity entity)
        where T : IDomainEvent =>
        entity.DomainEvents.OfType<T>().SingleOrDefault()
        ?? throw new InvalidOperationException($"{typeof(T).Name} was not published");
}
