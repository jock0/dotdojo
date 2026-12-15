using System.Security.Cryptography;
using DotDojo.Modules.Diffusion.Application.Abstractions.LinkedIn;
using DotDojo.Modules.Diffusion.Infrastructure.Database;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DotDojo.Modules.Diffusion.Infrastructure.Security;

/// <summary>
/// The Data Protection key ring of Diffusion, apart from the one of the host: its keys live in
/// <c>diffusion.data_protection_keys</c> (the file system of the container is ephemeral), and choosing where they live
/// is no business of the rest of the site (antiforgery, Blazor circuits). It owns a small container of its own, holding
/// only the key manager and a <see cref="DiffusionDbContext"/> on the same database.
/// </summary>
internal sealed class DiffusionKeyRing : IDisposable
{
    internal const string ApplicationName = "DotDojo.Diffusion";

    private readonly ServiceProvider _services;

    public DiffusionKeyRing(Action<IServiceCollection> addDbContext, ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(addDbContext);

        var services = new ServiceCollection();
        services.AddSingleton(loggerFactory);
        services.AddLogging();
        addDbContext(services);
        services.AddDataProtection()
            .SetApplicationName(ApplicationName)
            .PersistKeysToDbContext<DiffusionDbContext>();

        _services = services.BuildServiceProvider();
        Provider = _services.GetRequiredService<IDataProtectionProvider>();
    }

    public IDataProtectionProvider Provider { get; }

    public void Dispose() => _services.Dispose();
}

/// <summary>Encrypts the LinkedIn token with the key ring of Diffusion, under a purpose of its own.</summary>
internal sealed class DataProtectionAccessTokenProtector(DiffusionKeyRing keyRing) : IAccessTokenProtector
{
    internal const string Purpose = "DotDojo.Diffusion.LinkedIn.AccessToken";

    private readonly IDataProtector _protector = keyRing.Provider.CreateProtector(Purpose);

    public string Protect(string accessToken) => _protector.Protect(accessToken);

    public string? Unprotect(string protectedAccessToken)
    {
        try
        {
            return _protector.Unprotect(protectedAccessToken);
        }
        catch (CryptographicException)
        {
            // Lost keys or an altered value: the token is gone, a new connection gives another one.
            return null;
        }
    }
}
