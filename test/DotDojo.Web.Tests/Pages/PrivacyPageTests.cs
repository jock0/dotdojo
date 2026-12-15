using Bunit;
using DotDojo.Web.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>The privacy page says what the anonymous counter of the question of the day keeps, in both languages.</summary>
public sealed class PrivacyPageTests : BunitContext
{
    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void AnonymousCount_Should_SayWhatIsKept_AndNothingElse()
    {
        IRenderedComponent<PrivacyPage> page = Render<PrivacyPage>();

        string text = page.Find("[data-anonymous-count]").TextContent;
        text.Should().Contain("compte ses réponses de façon anonyme")
            .And.Contain("le jour, la question, l'option choisie, si elle est juste et le site d'où elle vient")
            .And.Contain("ni adresse IP, ni cookie, ni identifiant");
    }

    [Fact]
    public void AnonymousCount_Should_SpeakEnglish_UnderEn()
    {
        Navigation.NavigateTo("en/confidentialite");

        IRenderedComponent<PrivacyPage> page = Render<PrivacyPage>();

        page.Find("[data-anonymous-count]").TextContent
            .Should().Contain("counts its answers anonymously").And.Contain("no IP address, no cookie, no identifier");
    }
}
