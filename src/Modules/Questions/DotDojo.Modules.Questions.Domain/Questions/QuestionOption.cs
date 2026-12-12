namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>Une réponse possible à une question, repérée par sa lettre (A à F).</summary>
public sealed record QuestionOption(string Key, LocalizedText Text)
{
    // For EF Core, which cannot pass a nested complex value (Text) to the constructor.
    private QuestionOption()
        : this(string.Empty, new LocalizedText(string.Empty, string.Empty))
    {
    }
}
