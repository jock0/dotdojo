using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Browser;
using DotDojo.Web.Pages;
using DotDojo.Web.Tests.Abstractions;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>The belt of each theme on the Progress page (ADR 0010).</summary>
public sealed class ProgressPageTests : BunitContext
{
    public ProgressPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.Setup<string?>("localStorage.getItem", _ => true).SetResult(Guid.NewGuid().ToString());
        Services.AddSingleton<IDojoApi>(new FakeDojoApi());
        Services.AddScoped<BrowserStore>();
    }

    [Fact]
    public void Theme_Should_ShowItsBelt_AndThePointsMastered()
    {
        IRenderedComponent<ProgressPage> page = Render<ProgressPage>();

        page.WaitForAssertion(() => page.Find(".belt-name").TextContent.Should().Be("Ceinture verte"));
        page.Find(".belt img").GetAttribute("src").Should().EndWith("dotdojo-ceinture-verte.svg");
        page.Find(".belt").TextContent.Should().Contain("45 % des points du thème maîtrisés");
    }
}
