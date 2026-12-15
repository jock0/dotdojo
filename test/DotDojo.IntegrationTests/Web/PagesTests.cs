using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DotDojo.Common.Domain;
using DotDojo.IntegrationTests.Abstractions;
using DotDojo.Modules.Questions.Application.Questions.ImportQuestions;
using DotDojo.Modules.Sessions.Domain.Katas;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DotDojo.IntegrationTests.Web;

/// <summary>The user interface served by the API host: pages in both languages, static assets, themes listed.</summary>
public sealed class PagesTests : BaseIntegrationTest
{
    // The theme choice is checked on its redirect and its cookie: a client that follows neither.
    private readonly IntegrationTestWebAppFactory factory;

    public PagesTests(IntegrationTestWebAppFactory factory)
        : base(factory) => this.factory = factory;

    private static readonly JsonArray EfCoreFile = PublishedQuestions("dotnet.efcore");

    private static readonly int QuestionsInBank = PublishedQuestionsInBank;

    [Fact]
    public async Task Home_Should_ShowTheHook_AndTheFamilies()
    {
        string html = await PageAsync("/");

        html.Should().Contain("<html lang=\"fr\" data-theme=\"dojo\" data-mode=\"dojo\">");
        html.Should().Contain("Une question, une explication, zéro trou en entretien.");
        html.Should().Contain("href=\"katas?famille=data\"").And.Contain("Données");
    }

    [Fact]
    public async Task Home_Should_SpeakEnglish_UnderEn()
    {
        string html = await PageAsync("/en");

        html.Should().Contain("<html lang=\"en\" data-theme=\"dojo\" data-mode=\"dojo\">");
        html.Should().Contain("One question, one explanation, no gap at the interview.");
        html.Should().Contain("href=\"en/katas?famille=data\"");
        html.Should().Contain("href=\"langue/fr?retour=%2F\"", "the language switch leads back to the French home page");
    }

    [Fact]
    public async Task Katas_Should_ListTheThemes_WithALinkToStartAKata()
    {
        await LoadBankAsync();

        string html = await PageAsync("/katas");

        html.Should().Contain("EF Core").And.Contain("href=\"katas/new/dotnet.efcore\"");
        html.Should().Contain($"{CountIn(EfCoreFile, "junior", "medior")} questions", "a white belt plays junior and medior");
    }

    [Fact]
    public async Task Katas_Should_LockTheLevelsAboveTheBelt_InDojoMode()
    {
        await LoadBankAsync();

        string html = await PageAsync("/katas");

        // The server renders the white belt: Senior and Expert visible, locked, not links; the script opens the others.
        html.Should().Contain("Tous (Junior + Medior)");
        html.Should().Contain("aria-disabled=\"true\" title=\"Se débloque à la ceinture verte\"");
        html.Should().Contain("aria-disabled=\"true\" title=\"Se débloque à la ceinture bleue\"");
        html.Should().NotContain(" href=\"katas?niveau=Senior\"", "only data-href keeps the address, for the script");
        html.Should().Contain("Senior se débloque à la ceinture verte").And.Contain("Expert se débloque à la ceinture bleue");
        html.Should().Contain("Junior · Medior");
        System.Text.RegularExpressions.Regex.Matches(html, "class=\"mode-switch").Should().HaveCount(1, "one switch only, in the header");
    }

    [Fact]
    public async Task ModeChoice_Should_KeepTheModeInACookie_AndComeBackToThePage()
    {
        HttpClient client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });

        HttpResponseMessage chosen = await client.GetAsync("/mode/libre?retour=%2Fkatas%3Fniveau%3DExpert");

        chosen.StatusCode.Should().Be(HttpStatusCode.Redirect);
        chosen.Headers.Location!.OriginalString.Should().Be("/katas?niveau=Expert");
        chosen.Headers.GetValues("Set-Cookie").Single()
            .Should().StartWith("dotdojo.mode=libre;").And.Contain("max-age=31536000").And.Contain("httponly").And.Contain("samesite=lax");
        (await client.GetAsync("/mode/unknown?retour=%2F")).Headers.GetValues("Set-Cookie").Single()
            .Should().StartWith("dotdojo.mode=dojo;");
    }

    [Fact]
    public async Task FreeMode_Should_OpenEveryLevel_AndHideEverythingAboutGrades()
    {
        await LoadBankAsync();

        string katas = await PageAsync("/katas", free: true);

        katas.Should().Contain("data-mode=\"libre\"");
        katas.Should().Contain($"{EfCoreFile.Count} questions", "every level is open");
        katas.Should().Contain("aria-label=\"Jouer le kata EF Core\"").And.Contain("Jouer");
        katas.Should().NotContain("data-mastery", "nothing is counted: no mastery on the cards");
        katas.Should().NotContain("data-grade-card").And.NotContain("data-sensei");
        katas.Should().NotContain("aria-disabled=\"true\"").And.NotContain("se débloque");
        katas.Should().NotContain("href=\"progression\"", "the Progress page leaves the menu");
        katas.Should().Contain("Mode libre").And.Contain("Repasser en mode Dojo");

        string home = await PageAsync("/", free: true);
        home.Should().NotContain("data-grade-start").And.NotContain("data-sensei");
    }

    [Theory]
    [InlineData("/progression", "/katas")]
    [InlineData("/en/progression", "/en/katas")]
    [InlineData("/examen/00000000-0000-0000-0000-000000000001", "/katas")]
    public async Task FreeMode_Should_LeadTheGradePagesToTheKatas(string path, string location)
    {
        HttpClient client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("Cookie", "dotdojo.mode=libre");

        HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.Redirect, HttpStatusCode.Found);
        new Uri(new Uri("http://localhost/"), response.Headers.Location!).AbsolutePath.Should().Be(location);
    }

    [Fact]
    public async Task Rules_Should_BeOnTheAboutPage_AndLinkedFromTheHomePage()
    {
        (await PageAsync("/")).Should().Contain("href=\"a-propos\"");

        // French typography: a no-break space before the question mark.
        string about = WebUtility.HtmlDecode(await PageAsync("/a-propos"));
        about.Should().Contain("id=\"regles\"").And.Contain("Les règles du dojo");
        about.Should().Contain("Niveaux à débloquer").And.Contain("Examen raté ?").And.Contain("Mode libre");
        about.Should().NotContain("Voir le code", "the footer already links the code, the documentation and the site");
    }

    [Fact]
    public async Task Katas_Should_CountAndStartAtTheChosenLevel()
    {
        await LoadBankAsync();
        int senior = EfCoreFile.Count(q => q!["level"]!.GetValue<string>() == "senior");

        string html = await PageAsync("/katas?niveau=Senior&famille=data");

        html.Should().Contain("href=\"katas/new/dotnet.efcore?niveau=Senior\"");
        html.Should().Contain($"{senior} questions");
        html.Should().NotContain("katas/new/dotnet.csharp", "C# belongs to another family");
    }

    [Fact]
    public async Task Katas_Should_MakeEachCardOneLink_ToStartItsKata()
    {
        await LoadBankAsync();

        string html = await PageAsync("/katas");

        html.Should().Contain("href=\"katas/new/dotnet.efcore\"").And.Contain("aria-label=\"Débuter le kata EF Core\"");
        html.Should().Contain("data-theme-code=\"dotnet.messaging\"").And.Contain("aria-label=\"Débuter le kata Messagerie\"");
        html.Should().NotContain(" pts", "the points of mastery are no longer shown on the cards");
        System.Text.RegularExpressions.Regex.Matches(html, "data-theme-code=\"dotnet.efcore\"").Should().HaveCount(1, "one card per theme");
        html.Should().Contain("data-grade-card").And.Contain("pas encore assez de réponses");
    }

    [Fact]
    public async Task ThemeChoice_Should_KeepTheThemeInACookie_AndComeBackToThePage()
    {
        HttpClient client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });

        HttpResponseMessage chosen = await client.GetAsync("/theme/dracula?retour=%2Fen%2Fkatas%3Fniveau%3DSenior");

        chosen.StatusCode.Should().Be(HttpStatusCode.Redirect);
        chosen.Headers.Location!.OriginalString.Should().Be("/en/katas?niveau=Senior");
        string cookie = chosen.Headers.GetValues("Set-Cookie").Single();
        cookie.Should().StartWith("dotdojo.theme=dracula;").And.Contain("httponly").And.Contain("samesite=lax");

        using var request = new HttpRequestMessage(HttpMethod.Get, "/katas");
        request.Headers.Add("Cookie", "dotdojo.theme=dracula");
        string html = await (await client.SendAsync(request)).Content.ReadAsStringAsync();
        html.Should().Contain("data-theme=\"dracula\"");
        // One button, named after the current theme, that asks for the next one: Dracula, the last, leads back to Dojo.
        html.Should().Contain("<form class=\"theme-switch\" method=\"get\" action=\"theme/dojo\"");
        html.Should().Contain("<input type=\"hidden\" name=\"retour\" value=\"/katas\"");
        WebUtility.HtmlDecode(html).Should().Contain("aria-label=\"Thème : Dracula, cliquer pour changer\"");
        html.Should().NotContain("href=\"theme/", "the four theme tabs are gone");
    }

    [Theory]
    [InlineData("/theme/dracula?retour=%2F%2Fevil.example", "/")]
    [InlineData("/theme/dracula?retour=https%3A%2F%2Fevil.example", "/")]
    [InlineData("/theme/unknown?retour=%2Fkatas", "/katas")]
    public async Task ThemeChoice_Should_StayOnTheSite_AndFallBackToDojo(string path, string location)
    {
        HttpClient client = factory.CreateClient(new() { AllowAutoRedirect = false, HandleCookies = false });

        HttpResponseMessage chosen = await client.GetAsync(path);

        chosen.Headers.Location!.OriginalString.Should().Be(location);
        chosen.Headers.GetValues("Set-Cookie").Single().Should().StartWith(path.Contains("unknown") ? "dotdojo.theme=dojo;" : "dotdojo.theme=dracula;");
    }

    [Fact]
    public async Task Pages_Should_UseTheDefaultTheme_WithoutACookie()
    {
        string html = await PageAsync("/");

        html.Should().Contain("data-theme=\"dojo\"");
    }

    [Fact]
    public async Task ThemesApi_Should_CountTheActiveQuestionsOfEachTheme()
    {
        await LoadBankAsync();

        JsonArray themes = (await Client.GetFromJsonAsync<JsonArray>("api/themes"))!;

        JsonNode efCore = themes.Single(t => t!["themeCode"]!.GetValue<string>() == "dotnet.efcore")!;
        efCore["questionCount"]!.GetValue<int>().Should().Be(EfCoreFile.Count);
        themes.Sum(t => t!["questionCount"]!.GetValue<int>()).Should().Be(QuestionsInBank);
    }

    [Theory]
    [InlineData("/a-propos", "Les règles du dojo")]
    [InlineData("/en/a-propos", "The rules of the dojo")]
    [InlineData("/confidentialite", "ni publicité, ni traceur")]
    [InlineData("/confidentialite", "Quatre cookies au plus, aucun pour la publicité")]
    [InlineData("/question-du-jour", "<dotdojo-question-du-jour lang=\"fr\">")]
    [InlineData("/en/question-du-jour", "<dotdojo-question-du-jour lang=\"en\">")]
    [InlineData("/", "data-grade-start")]
    public async Task StaticPages_Should_BeServed(string path, string text)
    {
        string html = await PageAsync(path);

        html.Should().Contain(text);
    }

    [Theory]
    [InlineData("/progression")]
    [InlineData("/en/progression")]
    [InlineData("/katas/new/dotnet.efcore")]
    [InlineData("/katas/00000000-0000-0000-0000-000000000001")]
    [InlineData("/en/katas/00000000-0000-0000-0000-000000000001")]
    [InlineData("/examen/00000000-0000-0000-0000-000000000001")]
    public async Task InteractivePages_Should_BeServed(string path)
    {
        string html = await PageAsync(path);

        html.Should().Contain("_framework/blazor.web.js", "the page must start the interactive circuit");
    }

    [Theory]
    [InlineData("/examen", "/progression")]
    [InlineData("/en/examen", "/en/progression")]
    [InlineData("/examen/new/dotnet.efcore", "/progression")]
    [InlineData("/en/examen/new/dotnet.efcore?niveau=Senior", "/en/progression")]
    public async Task ThemeExamPages_Should_LeadToTheProgressPage(string path, string location)
    {
        // One exam per belt (ADR 0011): the addresses of the exam on one theme are gone.
        HttpClient client = factory.CreateClient(new() { AllowAutoRedirect = false });

        HttpResponseMessage response = await client.GetAsync(path);

        response.StatusCode.Should().BeOneOf(HttpStatusCode.Redirect, HttpStatusCode.Found);
        new Uri(new Uri("http://localhost/"), response.Headers.Location!).AbsolutePath.Should().Be(location);
    }

    [Fact]
    public async Task NoRoute_Should_StartAnExamOnOneTheme()
    {
        await LoadBankAsync();

        HttpResponseMessage started = await Client.PostAsJsonAsync(
            "api/exams",
            new { themeCode = "dotnet.efcore", learnerId = Guid.NewGuid(), questionCount = 3, durationInMinutes = 10 });

        started.IsSuccessStatusCode.Should().BeFalse();
        started.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
        SessionsDb.ChangeTracker.Clear();
        (await SessionsDb.Set<QuizSession>().CountAsync(s => s.Mode == SessionMode.Exam && s.ThemeCode == "dotnet.efcore"))
            .Should().Be(0, "every exam is a grade exam, drawn from every family");
    }

    [Theory]
    [InlineData("/_framework/blazor.web.js")]
    [InlineData("/_content/DotDojo.Web/app.css")]
    [InlineData("/_content/DotDojo.Web/dotdojo-ceinture-noire.svg")]
    [InlineData("/_content/DotDojo.Web/fonts/inter-latin-900-normal.woff2")]
    [InlineData("/_content/DotDojo.Web/widget/dotdojo-question-du-jour.js")]
    [InlineData("/_content/DotDojo.Web/widget/dotdojo-question-du-jour.css")]
    public async Task StaticAssets_Should_BeServed(string path)
    {
        HttpResponseMessage response = await Client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static int CountIn(JsonArray file, params string[] levels) =>
        file.Count(q => levels.Contains(q!["level"]!.GetValue<string>()));

    private async Task<string> PageAsync(string path, bool free = false)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (free)
        {
            request.Headers.Add("Cookie", "dotdojo.mode=libre");
        }

        HttpResponseMessage response = await Client.SendAsync(request);
        response.StatusCode.Should().Be(HttpStatusCode.OK, path);

        // Blazor writes accented letters as entities ("&#xE9;"): compare what the reader sees.
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    private async Task LoadBankAsync()
    {
        Result<ImportQuestionsReport> import = await Sender.Send(new ImportQuestionsCommand(ContentFolder));
        import.IsSuccess.Should().BeTrue();
        await ShouldReachAsync("sessions.questions", QuestionsInBank);
    }
}
