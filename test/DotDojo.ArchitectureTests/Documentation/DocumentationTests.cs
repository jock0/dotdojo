using System.Reflection;
using System.Xml.Linq;
using DotDojo.ArchitectureTests.Abstractions;
using FluentAssertions;

namespace DotDojo.ArchitectureTests.Documentation;

/// <summary>
/// Every public type of a documented layer has a summary (docs/guide/contribuer.md): the DocFX
/// Reference section reads them. The check uses the XML files the compiler writes next to each assembly.
/// </summary>
public class DocumentationTests : BaseTest
{
    private static readonly string[] DocumentedLayers = ["Domain", "Application", "IntegrationEvents", "Presentation"];

    public static TheoryData<string> DocumentedAssemblies()
    {
        IEnumerable<Assembly> modules = Modules.Values.SelectMany(assemblies => assemblies)
            .Where(assembly => DocumentedLayers.Any(layer => assembly.GetName().Name!.EndsWith($".{layer}", StringComparison.Ordinal)));

        Assembly[] common =
        [
            typeof(DotDojo.Common.Domain.Entity).Assembly,
            typeof(DotDojo.Common.Application.Messaging.ICommand).Assembly,
            typeof(DotDojo.Common.Presentation.Endpoints.IEndpoint).Assembly,
            typeof(DotDojo.Web.Api.IDojoApi).Assembly
        ];

        var names = new TheoryData<string>();
        foreach (string name in modules.Concat(common).Select(assembly => assembly.GetName().Name!).Distinct().Order())
        {
            names.Add(name);
        }

        return names;
    }

    [Theory]
    [MemberData(nameof(DocumentedAssemblies))]
    public void PublicTypes_Should_HaveASummary(string assemblyName)
    {
        var assembly = Assembly.Load(assemblyName);
        string xmlPath = Path.ChangeExtension(assembly.Location, ".xml");
        File.Exists(xmlPath).Should().BeTrue($"{assemblyName} must generate its XML documentation");

        HashSet<string> documented = [.. XDocument.Load(xmlPath).Descendants("member")
            .Where(member => !string.IsNullOrWhiteSpace(member.Element("summary")?.Value))
            .Select(member => member.Attribute("name")!.Value)];

        string[] missing = [.. assembly.GetExportedTypes()
            .Where(type => !type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute)))
            // _Imports.razor only holds the using directives of the components: Razor still makes it a class.
            .Where(type => type.Name != "_Imports")
            .Select(type => $"T:{type.FullName!.Replace('+', '.')}")
            .Where(id => !documented.Contains(id))
            .Order()];

        // Joined so that the failure lists every missing type, not only the first one.
        string.Join(Environment.NewLine, missing).Should().BeEmpty("every public type explains what it is in one sentence");
    }
}
