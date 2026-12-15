using System.Reflection;
using DotDojo.Modules.Diffusion.ArchitectureTests.Abstractions;
using FluentAssertions;
using NetArchTest.Rules;

namespace DotDojo.Modules.Diffusion.ArchitectureTests.Layers;

public class LayerTests : BaseTest
{
    [Fact]
    public void DomainLayer_ShouldNotHaveDependencyOn_ApplicationLayer()
    {
        Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOn(ApplicationAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void DomainLayer_ShouldNotHaveDependencyOn_InfrastructureLayer()
    {
        Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOn(InfrastructureAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void ApplicationLayer_ShouldNotHaveDependencyOn_InfrastructureLayer()
    {
        Types.InAssembly(ApplicationAssembly)
            .Should()
            .NotHaveDependencyOn(InfrastructureAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void DomainLayer_ShouldNotHaveDependencyOn_PresentationLayer()
    {
        Types.InAssembly(DomainAssembly)
            .Should()
            .NotHaveDependencyOn(PresentationAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void ApplicationLayer_ShouldNotHaveDependencyOn_PresentationLayer()
    {
        Types.InAssembly(ApplicationAssembly)
            .Should()
            .NotHaveDependencyOn(PresentationAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void PresentationLayer_ShouldNotHaveDependencyOn_InfrastructureLayer()
    {
        // The management pages reach LinkedIn and the database only through commands and queries of Application.
        Types.InAssembly(PresentationAssembly)
            .Should()
            .NotHaveDependencyOn(InfrastructureAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void PresentationLayer_ShouldNotTouch_TheDomainDirectly()
    {
        Types.InAssembly(PresentationAssembly)
            .Should()
            .NotHaveDependencyOn(DomainAssembly.GetName().Name)
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void Module_ShouldNotDependOn_TheUserInterface_NorAnotherModule()
    {
        // The image comes from the host through IQuestionOfTheDayCardSource: never from DotDojo.Web or Questions.
        Types.InAssemblies([DomainAssembly, ApplicationAssembly, InfrastructureAssembly, PresentationAssembly, IntegrationEventsAssembly])
            .Should()
            .NotHaveDependencyOnAny(
                "DotDojo.Web",
                "DotDojo.Modules.Questions",
                "DotDojo.Modules.Sessions",
                "DotDojo.Modules.Progression",
                "SkiaSharp")
            .GetResult()
            .ShouldBeSuccessful();
    }

    [Fact]
    public void Module_ShouldNotReference_TheAssembliesOfTheUserInterface_NorOfAnotherModule()
    {
        // The test above reads the types; this one reads the references, so that an unused reference fails too.
        string[] references = [.. new[] { DomainAssembly, ApplicationAssembly, InfrastructureAssembly, PresentationAssembly, IntegrationEventsAssembly }
            .SelectMany(assembly => assembly.GetReferencedAssemblies())
            .Select(reference => reference.Name!)];

        references.Should().NotContain(name =>
            name == "DotDojo.Web" ||
            name.StartsWith("DotDojo.Modules.", StringComparison.Ordinal) && !name.StartsWith("DotDojo.Modules.Diffusion.", StringComparison.Ordinal));
    }

    [Fact]
    public void IntegrationEvents_ShouldOnlyDependOn_Common()
    {
        AssemblyName[] references = IntegrationEventsAssembly.GetReferencedAssemblies();

        references.Select(r => r.Name ?? string.Empty).Should().NotContain(name => name.StartsWith("DotDojo.Modules.", StringComparison.Ordinal));
    }
}
