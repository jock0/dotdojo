using DotDojo.Common.Application.Messaging;

namespace DotDojo.Modules.Diffusion.Application.Posts.PublishQuestionOfTheDay;

/// <summary>
/// Publie une fois la question du jour <paramref name="Day"/> sur LinkedIn : un jour publié, en échec ou en cours
/// n'envoie plus rien (index unique jour, canal). En essai, le post est écrit au journal et sur disque au lieu d'être
/// envoyé, avec ou sans connexion à LinkedIn, une fois par jour. Hors essai, le jour est réservé avant tout envoi (ou
/// repris d'un essai, qui n'a rien envoyé), puis l'image et le post partent ; sans jeton utilisable (absent, expiré ou
/// illisible), ou quand LinkedIn refuse, le jour passe en échec avec sa raison, une alerte part par mail, et rien n'est
/// retenté. Lancée par l'ordonnanceur, ou par les boutons « Essai » et « Publier pour de vrai » de la page de gestion.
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

    /// <summary>
    /// Le jour était déjà traité sur ce canal : rien n'a été renvoyé. Un essai l'est par toute ligne du jour ; une
    /// publication réelle, par une ligne publiée, en échec ou en cours.
    /// </summary>
    AlreadyHandled,

    /// <summary>Pas encore de question du jour (banque vide) : rien n'est réservé, une exécution suivante peut publier.</summary>
    NoQuestion,

    /// <summary>LinkedIn a accepté le post ; son identifiant est enregistré, état « publié ».</summary>
    Published
}
