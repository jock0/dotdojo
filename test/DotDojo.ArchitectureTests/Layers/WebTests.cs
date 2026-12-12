using DotDojo.ArchitectureTests.Abstractions;
using NetArchTest.Rules;

namespace DotDojo.ArchitectureTests.Layers;

/// <summary>
/// The user interface talks to the application through IDojoApi only: it references no module, not even an
/// IntegrationEvents project. The API host is the one place that bridges both sides.
/// </summary>
public class WebTests : BaseTest
{
    [Fact]
    public void Web_ShouldNotDependOn_AnyModule()
    {
        Types.InAssembly(typeof(DotDojo.Web.Api.IDojoApi).Assembly)
            .Should()
            .NotHaveDependencyOn("DotDojo.Modules")
            .GetResult()
            .ShouldBeSuccessful();
    }
}
