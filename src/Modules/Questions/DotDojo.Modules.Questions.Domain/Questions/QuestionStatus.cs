namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>Où en est une question : brouillon, publiée (servie dans les katas) ou retirée.</summary>
public enum QuestionStatus
{
    /// <summary>En cours d'écriture : jamais servie.</summary>
    Draft = 1,
    /// <summary>Servie dans les katas et les examens.</summary>
    Published = 2,
    /// <summary>Retirée : plus servie, gardée pour l'historique.</summary>
    Retired = 3
}
