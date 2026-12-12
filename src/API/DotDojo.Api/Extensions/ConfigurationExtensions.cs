using Microsoft.Extensions.Configuration.Json;

namespace DotDojo.Api.Extensions;

internal static class ConfigurationExtensions
{
    /// <summary>
    /// Adds modules.{module}.json right after the appsettings files, so that user secrets,
    /// environment variables and the command line can still override a module setting.
    /// Appending them at the end would give the files the last word.
    /// </summary>
    internal static void AddModuleConfiguration(this IConfigurationManager configuration, string[] modules)
    {
        int position = LastAppSettingsIndex(configuration.Sources) + 1;

        foreach (string module in modules)
        {
            configuration.Sources.Insert(position++, JsonSource($"modules.{module}.json", optional: false));
            configuration.Sources.Insert(position++, JsonSource($"modules.{module}.Development.json", optional: true));
        }
    }

    private static int LastAppSettingsIndex(IList<IConfigurationSource> sources)
    {
        for (int i = sources.Count - 1; i >= 0; i--)
        {
            if (sources[i] is JsonConfigurationSource { Path: { } path } &&
                path.StartsWith("appsettings", StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return sources.Count - 1;
    }

    private static JsonConfigurationSource JsonSource(string path, bool optional)
    {
        var source = new JsonConfigurationSource { Path = path, Optional = optional, ReloadOnChange = true };
        source.ResolveFileProvider();
        return source;
    }
}
