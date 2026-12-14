using DotDojo.Web.Api;

namespace DotDojo.Web.Localization;

/// <summary>
/// Les textes propres à une page entière, en français et en anglais : la page introuvable, et la description que les
/// moteurs de recherche et les aperçus de partage affichent pour chaque page.
/// </summary>
internal static class PageText
{
    // French typography: a narrow no-break space (U+202F) before ":" and ";", never alone at the start of a line.
    private const string Narrow = "\x202F";

    // Not found.
    public static readonly Text NotFoundTitle = new("Page not found", "Page introuvable");

    public static readonly Text NotFoundLead = new(
        "This address leads nowhere in the dojo: the page has moved, or the link has a typo.",
        $"Cette adresse ne mène nulle part dans le dojo{Narrow}: la page a changé de place, ou le lien comporte une faute de frappe.");

    public static readonly Text BackHome = new("Back to the home page", "Retour à l'accueil");

    public static readonly Text SeeTheKatas = new("See the katas", "Voir les katas");

    // Descriptions (meta description and og:description): one sentence, under 160 characters.
    public static readonly Text HomeDescription = new(
        "Practise for .NET interviews and the Scrum certification (PSM) with quizzes: one question, one explanation. Free, no account.",
        $"Révise les entretiens .NET et la certification Scrum (PSM) par QCM{Narrow}: une question, une explication. Gratuit, sans compte.");

    public static readonly Text KatasDescription = new(
        "Pick a .NET or Scrum theme and a level, from Junior to Expert, then answer its questions one by one, each with its explanation.",
        "Choisis un thème .NET ou Scrum et un niveau, de Junior à Expert, puis réponds à ses questions une à une, chacune avec son explication.");

    public static readonly Text ProgressDescription = new(
        "Your belt, your mastery per family and per theme, your next grade exam and the questions to review, with no account.",
        "Ta ceinture, ta maîtrise par famille et par thème, ton prochain examen de grade et les questions à revoir, sans compte.");

    public static readonly Text RulesDescription = new(
        "The rules of the dojo: belts, grade exams and their pass marks, levels to unlock, readiness and the free mode.",
        $"Les règles du dojo{Narrow}: ceintures, examens de grade et leurs seuils, niveaux à débloquer, préparation et mode libre.");

    public static readonly Text QuestionOfTheDayDescription = new(
        "One .NET or Scrum question a day, the same for everyone, corrected on the spot with its explanation.",
        "Une question .NET ou Scrum par jour, la même pour tout le monde, corrigée sur place avec son explication.");

    public static readonly Text PrivacyDescription = new(
        "What DotDojo keeps: no account, no advertising, no tracker; your answers under a random identifier, and the cookies of the site.",
        $"Ce que DotDojo garde{Narrow}: ni compte, ni publicité, ni traceur{Narrow}; tes réponses sous un identifiant tiré au hasard, et les cookies du site.");

    public static readonly Text NotFoundDescription = new(
        "This page does not exist on DotDojo.",
        "Cette page n'existe pas sur DotDojo.");
}
