using System.Globalization;
using DotDojo.Common.Domain;

namespace DotDojo.Common.Infrastructure.Email;

/// <summary>Why an email was not sent.</summary>
public static class EmailErrors
{
    /// <summary>The provider needs a setting that is missing (the Brevo API key).</summary>
    public static readonly Error NotConfigured = Error.Failure("Email.NotConfigured", "The email provider is not configured.");

    /// <summary>The provider could not be reached.</summary>
    public static readonly Error Unreachable = Error.Failure("Email.Unreachable", "The email provider could not be reached.");

    /// <summary>The provider answered with an error status.</summary>
    public static Error Refused(int status) => Error.Failure(
        "Email.Refused",
        string.Create(CultureInfo.InvariantCulture, $"The email provider refused the message with status {status}."));
}
