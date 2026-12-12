using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Questions.Application.Questions.GetQuestionOfTheDay;

/// <summary>
/// La question du jour, la même pour tous les visiteurs du jour <paramref name="Day"/> (UTC), avec sa correction :
/// le widget la corrige lui-même, sur la page qui l'accueille.
/// </summary>
public sealed record GetQuestionOfTheDayQuery(DateOnly Day) : IQuery<QuestionOfTheDayResponse>;

/// <summary>
/// La question du jour, en anglais et en français, avec ses bonnes réponses et son explication.
/// </summary>
/// <param name="Day">Le jour UTC de la question.</param>
/// <param name="Id">L'identifiant de la question.</param>
/// <param name="ThemeCode">Le thème, pour le lien vers un kata.</param>
/// <param name="Level">La difficulté, de Junior à Expert.</param>
/// <param name="HasSeveralAnswers">Vrai si plusieurs réponses sont attendues.</param>
/// <param name="Statement">L'énoncé.</param>
/// <param name="Options">Les réponses possibles, repérées par leur lettre.</param>
/// <param name="CorrectKeys">Les lettres des bonnes réponses.</param>
/// <param name="Explanation">L'explication montrée après la réponse.</param>
public sealed record QuestionOfTheDayResponse(
    DateOnly Day,
    string Id,
    string ThemeCode,
    string Level,
    bool HasSeveralAnswers,
    QuestionOfTheDayText Statement,
    IReadOnlyList<QuestionOfTheDayOption> Options,
    IReadOnlyList<string> CorrectKeys,
    QuestionOfTheDayText Explanation);

/// <summary>Un texte en anglais et en français ; le français se replie sur l'anglais tant qu'il manque.</summary>
/// <param name="En">Le texte anglais, toujours présent.</param>
/// <param name="Fr">Le texte français, éventuellement vide.</param>
public sealed record QuestionOfTheDayText(string En, string Fr)
{
    /// <summary>Le texte dans la langue demandée (<c>fr</c> ou <c>en</c>).</summary>
    public string In(string language) => language == "fr" && !string.IsNullOrWhiteSpace(Fr) ? Fr : En;
}

/// <summary>Une réponse possible de la question du jour.</summary>
/// <param name="Key">La lettre de la réponse.</param>
/// <param name="Text">Le texte de la réponse.</param>
public sealed record QuestionOfTheDayOption(string Key, QuestionOfTheDayText Text);
