using System.Globalization;
using System.Resources;
using DotDojo.Common.Application.Email;
using DotDojo.Common.Domain;
using DotDojo.Modules.Diffusion.Application.Connections;
using DotDojo.Modules.Diffusion.Domain.Connections;

namespace DotDojo.Modules.Diffusion.Application.LinkedIn;

/// <summary>
/// Les mails d'alerte sur la connexion à LinkedIn, tirés des modèles en ressources (AlertTemplates.resx,
/// AlertTemplates.fr.resx). Chaque mail est bilingue, le français d'abord, et part au destinataire par défaut de la
/// configuration (<c>Email:DefaultTo</c>, info@maconsult.ltd). Aucun ne cite le jeton.
/// </summary>
public static class LinkedInAlerts
{
    /// <summary>La ligne qui sépare le français de l'anglais dans le corps.</summary>
    public const string LanguageSeparator = "\n\n----\n\n";

    private static readonly ResourceManager Templates = new(
        "DotDojo.Modules.Diffusion.Application.LinkedIn.AlertTemplates",
        typeof(LinkedInAlerts).Assembly);

    /// <summary>Le jeton expire bientôt, ou a déjà expiré : il faut se reconnecter.</summary>
    public static EmailMessage Expiry(LinkedInConnection connection, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(connection);

        bool expired = connection.IsExpired(utcNow);
        object[] values = [connection.DaysLeft(utcNow), connection.AuthorUrn, connection.ExpiresOnUtc];

        return Bilingual(
            expired ? "ExpiredSubject" : "ExpirySubject",
            expired ? "ExpiredBody" : "ExpiryBody",
            values);
    }

    /// <summary>
    /// Le post du jour <paramref name="day"/> n'est pas parti faute de jeton utilisable : absent
    /// (<paramref name="connection"/> null), expiré ou illisible.
    /// </summary>
    public static EmailMessage PublishBlocked(DateOnly day, LinkedInConnection? connection, DateTime utcNow)
    {
        string reason = connection switch
        {
            null => "ReasonNotConnected",
            _ when connection.IsExpired(utcNow) => "ReasonExpired",
            _ => "ReasonUnreadable"
        };

        object[] values =
        [
            connection?.DaysLeft(utcNow) ?? 0,
            connection?.AuthorUrn ?? string.Empty,
            connection?.ExpiresOnUtc ?? utcNow,
            day.ToDateTime(TimeOnly.MinValue)
        ];

        return new EmailMessage(
            $"{Format("PublishFailedSubject", Languages.French, values)} / {Format("PublishFailedSubject", Languages.English, values)}",
            string.Concat(
                Format("PublishFailedBody", Languages.French, [.. values, Format(reason, Languages.French, values)]),
                LanguageSeparator,
                Format("PublishFailedBody", Languages.English, [.. values, Format(reason, Languages.English, values)])));
    }

    /// <summary>
    /// Le post du jour <paramref name="day"/> n'est pas parti, ou son issue est inconnue : LinkedIn a refusé le jeton,
    /// une étape a échoué, ou la création du post n'a pas eu de réponse. Le mail cite le code de
    /// <paramref name="error"/>, jamais sa description.
    /// </summary>
    public static EmailMessage PublishFailed(DateOnly day, Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        object[] values = [0, string.Empty, day.ToDateTime(TimeOnly.MinValue), day.ToDateTime(TimeOnly.MinValue), error.Code];

        return error.Code switch
        {
            LinkedInErrors.TokenRefusedCode => new EmailMessage(
                $"{Format("PublishFailedSubject", Languages.French, values)} / {Format("PublishFailedSubject", Languages.English, values)}",
                string.Concat(
                    Format("PublishFailedBody", Languages.French, [.. values[..4], Format("ReasonRefused", Languages.French, values)]),
                    LanguageSeparator,
                    Format("PublishFailedBody", Languages.English, [.. values[..4], Format("ReasonRefused", Languages.English, values)]))),
            LinkedInErrors.PostOutcomeUnknownCode => Bilingual("PublishUncertainSubject", "PublishUncertainBody", values),
            _ => Bilingual("PublishFailedSubject", "PublishErrorBody", values)
        };
    }

    private static EmailMessage Bilingual(string subject, string body, object[] values) =>
        new(
            $"{Format(subject, Languages.French, values)} / {Format(subject, Languages.English, values)}",
            string.Concat(
                Format(body, Languages.French, values),
                LanguageSeparator,
                Format(body, Languages.English, values)));

    private static string Format(string name, string language, object[] values)
    {
        var culture = CultureInfo.GetCultureInfo(language);
        string template = Templates.GetString(name, culture)
                          ?? throw new InvalidOperationException($"The alert template {name} is missing.");

        return string.Format(culture, template, values);
    }
}
