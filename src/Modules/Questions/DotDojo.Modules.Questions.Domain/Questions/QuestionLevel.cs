namespace DotDojo.Modules.Questions.Domain.Questions;

/// <summary>
/// La difficulté d'une question, de Junior à Expert ; la valeur est le nombre de points de la pastille.
/// </summary>
public enum QuestionLevel
{
    /// <summary>Demande une définition ou un fait.</summary>
    Junior = 1,

    /// <summary>Demande de choisir entre deux notions, d'appliquer une règle ou de déjouer une idée reçue.</summary>
    Medior = 2,

    /// <summary>Demande un diagnostic de production ou un arbitrage dans une situation ambiguë.</summary>
    Senior = 3,

    /// <summary>Porte sur le fonctionnement interne ou un cas rare.</summary>
    Expert = 4
}
