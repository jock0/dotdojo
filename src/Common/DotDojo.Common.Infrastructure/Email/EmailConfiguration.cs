using DotDojo.Common.Application.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Common.Infrastructure.Email;

/// <summary>Registers the <see cref="IEmailSender"/> chosen by <c>Email:Provider</c>.</summary>
public static class EmailConfiguration
{
    /// <summary>
    /// Binds the <c>Email</c> section and registers its provider: <see cref="LogEmailSender"/> by default,
    /// <see cref="BrevoEmailSender"/> as a typed HTTP client when <c>Email:Provider</c> is <c>Brevo</c>.
    /// </summary>
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection section = configuration.GetSection(EmailOptions.Section);
        services.AddOptions<EmailOptions>().Bind(section);

        EmailOptions settings = section.Get<EmailOptions>() ?? new EmailOptions();
        if (settings.Provider == EmailProvider.Brevo)
        {
            services
                .AddHttpClient<IEmailSender, BrevoEmailSender>(client => client.BaseAddress = settings.Brevo.BaseAddress)
                // The api-key header holds a secret. Redacting the logged headers is not enough: at Trace, the HTTP
                // client logging still hands their raw values to a structured logger (Serilog) as properties. It is
                // removed for this client; BrevoEmailSender logs the outcome itself, without the key.
                .RemoveAllLoggers();
        }
        else
        {
            services.AddSingleton<IEmailSender, LogEmailSender>();
        }

        return services;
    }
}
