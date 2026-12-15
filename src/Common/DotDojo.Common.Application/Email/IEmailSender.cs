using DotDojo.Common.Domain;

namespace DotDojo.Common.Application.Email;

/// <summary>
/// Envoie un mail au nom de DotDojo : une alerte au propriétaire du site, jamais un message à un visiteur. L'hôte
/// choisit le fournisseur dans la configuration (<c>Email:Provider</c>) ; par défaut, le message est seulement écrit
/// au journal.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Envoie <paramref name="message"/> ; un refus du fournisseur revient en échec, jamais en exception.
    /// </summary>
    Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

/// <summary>Un mail en texte brut ; sans <paramref name="To"/>, il part au destinataire par défaut de la configuration.</summary>
/// <param name="Subject">Le sujet.</param>
/// <param name="TextBody">Le corps, en texte brut.</param>
/// <param name="To">L'adresse du destinataire, ou <see langword="null"/> pour le destinataire par défaut.</param>
public sealed record EmailMessage(string Subject, string TextBody, string? To = null);
