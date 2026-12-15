using DotDojo.ArchitectureTests.Abstractions;
using FluentAssertions;
using NetArchTest.Rules;

namespace DotDojo.ArchitectureTests.Layers;

/// <summary>
/// A module talks to another one only through the other module's IntegrationEvents (ADR 0002).
/// These tests must never be weakened to make a build pass.
/// </summary>
public class ModuleTests : BaseTest
{
    public static TheoryData<string> ModuleNames => new(Modules.Keys);

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_ShouldNotDependOn_InternalLayersOfOtherModules(string module)
    {
        string[] forbidden = [.. Modules.Keys.Where(other => other != module).SelectMany(InternalNamespacesOf)];

        Types.InAssemblies(Modules[module])
            .Should()
            .NotHaveDependencyOnAny(forbidden)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Theory]
    [MemberData(nameof(ModuleNames))]
    public void Module_ShouldNotDependOn_TheUserInterface(string module)
    {
        // What a module needs from the site (the image of the question of the day for Diffusion) goes through a port
        // of its Application that the host implements.
        Types.InAssemblies(Modules[module])
            .Should()
            .NotHaveDependencyOn("DotDojo.Web")
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void EveryModuleProject_IsCovered()
    {
        DirectoryInfo modulesFolder = new(Path.Combine(FindRepositoryRoot(), "src", "Modules"));

        string[] projects = [.. modulesFolder
            .EnumerateFiles("*.csproj", SearchOption.AllDirectories)
            .Select(f => Path.GetFileNameWithoutExtension(f.Name))
            .Where(name => !name.EndsWith("Tests", StringComparison.Ordinal))];

        string[] covered = [.. Modules.Values.SelectMany(a => a).Select(a => a.GetName().Name!)];

        projects.Should().NotBeEmpty();
        projects.Should().BeSubsetOf(covered, "a new module project must be added to BaseTest.Modules");
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);

        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "DotDojo.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("DotDojo.slnx not found above the test folder");
    }
}
