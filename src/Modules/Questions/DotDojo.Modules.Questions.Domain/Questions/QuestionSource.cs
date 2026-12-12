namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>La référence qui appuie la réponse : une section du Scrum Guide, une page Microsoft Learn…</summary>
public sealed record QuestionSource(string Title, Uri? Url);
