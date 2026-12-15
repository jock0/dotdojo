using Bunit;
using DotDojo.Web.Api;
using DotDojo.Web.Layout;
using DotDojo.Web.Localization;
using DotDojo.Web.Pages;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace DotDojo.Web.Tests.Pages;

/// <summary>
/// The head of every page for search engines and link previews: its own description in its language, Open Graph,
/// the canonical address without the query, and the address of the page in each language.
/// </summary>
public sealed class PageMetaTests : BunitContext
{
    public PageMetaTests() =>
        // HeadOutlet asks the browser for the title already there: no browser in a test.
        JSInterop.Mode = JSRuntimeMode.Loose;

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private static readonly Type[] Described =
        [typeof(Home), typeof(KatasPage), typeof(ProgressPage), typeof(AboutPage), typeof(QuestionOfTheDayPage), typeof(PrivacyPage), typeof(NotFoundPage)];

    public static TheoryData<Type> DescribedPages() => new(Described);

    [Fact]
    public void Head_Should_DescribeThePage_InTheLanguageOfItsAddress()
    {
        Navigation.NavigateTo("en/a-propos?x=1#regles");

        IRenderedComponent<IComponent> head = RenderHead(typeof(AboutPage));

        Meta(head, "name", "description").Should().Be(PageText.RulesDescription.En);
        Meta(head, "property", "og:title").Should().Be("DotDojo — The rules of the dojo");
        Meta(head, "property", "og:description").Should().Be(PageText.RulesDescription.En);
        Meta(head, "property", "og:type").Should().Be("website");
        Meta(head, "property", "og:locale").Should().Be("en_GB");
        Meta(head, "property", "og:url").Should().Be("https://dotdojo.maconsult.ltd/en/a-propos");
        Meta(head, "property", "og:image").Should().Be("https://dotdojo.maconsult.ltd/_content/DotDojo.Web/dotdojo-apercu-en.png");
        Meta(head, "property", "og:image:width").Should().Be("1200");
        Meta(head, "property", "og:image:height").Should().Be("627");
        head.Find("link[rel=canonical]").GetAttribute("href").Should().Be("https://dotdojo.maconsult.ltd/en/a-propos", "a query is not another page");
        Alternates(head).Should().Equal(
            "fr https://dotdojo.maconsult.ltd/a-propos",
            "en https://dotdojo.maconsult.ltd/en/a-propos",
            "x-default https://dotdojo.maconsult.ltd/a-propos");
    }

    [Fact]
    public void HomePage_Should_PointToBothHomes()
    {
        Navigation.NavigateTo("/");

        IRenderedComponent<IComponent> head = RenderHead(typeof(Home));

        Meta(head, "name", "description").Should().Be(PageText.HomeDescription.Fr);
        Meta(head, "property", "og:locale").Should().Be("fr_FR");
        Meta(head, "property", "og:image").Should().Be("https://dotdojo.maconsult.ltd/_content/DotDojo.Web/dotdojo-apercu.png");
        head.Find("link[rel=canonical]").GetAttribute("href").Should().Be("https://dotdojo.maconsult.ltd/");
        Alternates(head).Should().Equal("fr https://dotdojo.maconsult.ltd/", "en https://dotdojo.maconsult.ltd/en", "x-default https://dotdojo.maconsult.ltd/");
    }

    [Fact]
    public void NotFoundPage_Should_AskNotToBeIndexed_AndHaveNoAlternate()
    {
        Navigation.NavigateTo("en/nowhere");

        IRenderedComponent<IComponent> head = RenderHead(typeof(NotFoundPage));

        Meta(head, "name", "robots").Should().Be("noindex");
        Meta(head, "name", "description").Should().Be(PageText.NotFoundDescription.En);
        head.FindAll("link[rel=canonical], link[rel=alternate]").Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(DescribedPages))]
    public void EachPage_Should_HaveItsOwnShortDescription_InBothLanguages(Type page)
    {
        foreach (string path in new[] { "page", "en/page" })
        {
            string description = Description(page, path);

            description.Should().NotBeNullOrWhiteSpace();
            description.Length.Should().BeLessThanOrEqualTo(160, "search engines cut a longer description");
            Described.Where(t => t != page).Select(other => Description(other, path))
                .Should().NotContain(description, "{0} needs a description of its own", page.Name);
        }
    }

    // One head per context: a second HeadOutlet would compete for the same section.
    private static string Description(Type page, string path)
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.GetRequiredService<NavigationManager>().NavigateTo(path);

        return Meta(RenderHead(context, page), "name", "description");
    }

    private IRenderedComponent<IComponent> RenderHead(Type page) => RenderHead(this, page);

    // The page's head goes through HeadOutlet, as in App.razor.
    private static IRenderedComponent<IComponent> RenderHead(BunitContext context, Type page) => context.Render(builder =>
    {
        builder.OpenComponent<HeadOutlet>(0);
        builder.CloseComponent();
        builder.OpenComponent<PageMeta>(1);
        builder.AddComponentParameter(2, nameof(PageMeta.Page), page);
        builder.CloseComponent();
    });

    private static string Meta(IRenderedComponent<IComponent> head, string attribute, string name) =>
        head.Find($"meta[{attribute}='{name}']").GetAttribute("content")!;

    private static IEnumerable<string> Alternates(IRenderedComponent<IComponent> head) =>
        head.FindAll("link[rel=alternate]").Select(l => $"{l.GetAttribute("hreflang")} {l.GetAttribute("href")}");
}
