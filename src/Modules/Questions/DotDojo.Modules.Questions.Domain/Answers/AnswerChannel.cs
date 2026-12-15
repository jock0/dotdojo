namespace DotDojo.Modules.Questions.Domain.Answers;

/// <summary>Par où une réponse à la question du jour est arrivée.</summary>
public enum AnswerChannel
{
    /// <summary>La page Question du jour de DotDojo, ouverte directement.</summary>
    Page,

    /// <summary>Le widget, posé sur un autre site autorisé.</summary>
    Widget,

    /// <summary>La page de DotDojo, ouverte par un lien qui nomme sa source (<c>?src=maconsult.ltd</c>).</summary>
    Link
}
