using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;

/// <summary>
/// Publie une fois la question du jour <paramref name="Day"/> sur LinkedIn : un jour déjà publié, essayé ou en échec
/// n'envoie plus rien. En essai, le post est écrit au journal et sur disque au lieu d'être envoyé, avec ou sans
/// connexion à LinkedIn. Hors essai, sans jeton utilisable (absent, expiré ou illisible), le jour passe en échec avec
/// sa raison, une alerte part par mail, et rien n'est retenté. Lancée par l'ordonnanceur.
/// </summary>
/// <param name="Day">Le jour (UTC) de la question.</param>
/// <param name="Language">La langue du texte et de l'image : <c>fr</c> ou <c>en</c>.</param>
/// <param name="PublicBaseUrl">L'adresse publique du site, pour le lien du post.</param>
/// <param name="DryRun">Vrai pour tout préparer sans rien envoyer.</param>
public sealed record PublishQuestionOfTheDayCommand(DateOnly Day, string Language, Uri PublicBaseUrl, bool DryRun)
    : ICommand<PublishOutcome>;

/// <summary>Ce qu'a fait une exécution de <see cref="PublishQuestionOfTheDayCommand"/>.</summary>
public enum PublishOutcome
{
    /// <summary>L'essai est enregistré : requête au journal, image sur disque, état « essai ».</summary>
    DryRun,

    /// <summary>Le jour était déjà traité sur ce canal : rien n'a été renvoyé.</summary>
    AlreadyHandled,

    /// <summary>Pas encore de question du jour (banque vide) : rien n'est réservé, une exécution suivante peut publier.</summary>
    NoQuestion
}
