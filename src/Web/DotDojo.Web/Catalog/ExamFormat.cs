namespace DotDojo.Web.Catalog;

/// <summary>Le format des examens proposés par le site : le nombre de questions et la durée annoncés et demandés.</summary>
internal static class ExamFormat
{
    /// <summary>Le nombre de questions d'un examen.</summary>
    public const int QuestionCount = 20;

    /// <summary>La durée d'un examen complet, en minutes ; un thème plus court a 90 secondes par question.</summary>
    public const int DurationInMinutes = 30;
}
