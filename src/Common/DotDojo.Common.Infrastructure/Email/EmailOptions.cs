namespace DotDojo.Common.Infrastructure.Email;

/// <summary>The providers of <see cref="Application.Email.IEmailSender"/>, chosen by <c>Email:Provider</c>.</summary>
public enum EmailProvider
{
    /// <summary>The default: the recipient and the subject go to the log, nothing leaves the process.</summary>
    Log,

    /// <summary>The Brevo transactional API (HTTP, v3).</summary>
    Brevo
}

/// <summary>The settings of the <c>Email</c> section.</summary>
public sealed class EmailOptions
{
    /// <summary>The name of the configuration section.</summary>
    public const string Section = "Email";

    /// <summary>The address DotDojo writes from and, by default, to.</summary>
    public const string DefaultAddress = "info@maconsult.ltd";

    /// <summary>Which provider sends the messages; <see cref="EmailProvider.Log"/> by default.</summary>
    public EmailProvider Provider { get; set; } = EmailProvider.Log;

    /// <summary>The sender address.</summary>
    public string From { get; set; } = DefaultAddress;

    /// <summary>The sender name shown by the mail client.</summary>
    public string FromName { get; set; } = "DotDojo";

    /// <summary>The recipient of a message that names none.</summary>
    public string DefaultTo { get; set; } = DefaultAddress;

    /// <summary>The settings of the Brevo provider.</summary>
    public BrevoOptions Brevo { get; set; } = new();
}

/// <summary>The settings of <c>Email:Brevo</c>.</summary>
public sealed class BrevoOptions
{
    /// <summary>The address of the Brevo API.</summary>
    public Uri BaseAddress { get; set; } = new("https://api.brevo.com/");

    /// <summary>
    /// The API key, sent in the <c>api-key</c> header. A secret: it comes from the environment
    /// (<c>Email__Brevo__ApiKey</c>), never from a file of the repository, and is never written to the log.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Hides the key from anyone who prints the options.</summary>
    public override string ToString() => $"Brevo at {BaseAddress}, key {(ApiKey.Length > 0 ? "set" : "missing")}";
}
