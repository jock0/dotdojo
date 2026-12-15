using System.Globalization;

namespace DotDojo.Modules.Diffusion.Infrastructure.Management;

/// <summary>
/// The settings of <c>Diffusion:Management</c>: the port of the management pages (the LinkedIn connection), apart
/// from the public port of the site. No port (the default): the pages do not exist at all.
/// </summary>
internal sealed class ManagementOptions
{
    public const string Section = "Diffusion:Management";

    /// <summary>The management port, 8081 in production; null keeps the management pages off.</summary>
    public int? Port { get; set; }

    /// <summary>
    /// The addresses Kestrel listens on once the management port is added to <paramref name="urls"/> (the
    /// <c>urls</c> setting, <c>ASPNETCORE_URLS</c>) or, when it is empty, to <paramref name="httpPorts"/>
    /// (<c>ASPNETCORE_HTTP_PORTS</c>). Returns the setting to change and its new value, keeping what was asked for.
    /// </summary>
    public static (string Key, string Value) ListenerSetting(string? urls, string? httpPorts, int port)
    {
        string management = port.ToString(CultureInfo.InvariantCulture);

        if (!string.IsNullOrWhiteSpace(urls))
        {
            return ("urls", $"{urls.TrimEnd(';')};http://*:{management}");
        }

        if (!string.IsNullOrWhiteSpace(httpPorts))
        {
            return ("http_ports", $"{httpPorts.TrimEnd(';')};{management}");
        }

        // Neither: Kestrel would listen on http://localhost:5000 alone; keep it, and add the management port.
        return ("urls", $"http://localhost:5000;http://*:{management}");
    }
}
