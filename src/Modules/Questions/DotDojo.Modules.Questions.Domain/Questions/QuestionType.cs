namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>Une seule bonne réponse ou plusieurs ; écrit <c>single</c> et <c>multiple</c> dans les fichiers.</summary>
public enum QuestionType
{
    /// <summary>Exactement une bonne réponse.</summary>
    SingleAnswer = 1,

    /// <summary>Au moins une bonne réponse.</summary>
    MultipleAnswers = 2
}
